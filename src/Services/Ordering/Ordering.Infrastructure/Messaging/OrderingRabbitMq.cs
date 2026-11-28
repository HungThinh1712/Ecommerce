using System.Text;
using System.Text.Json;
using EventBus.Messages.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Ordering.Infrastructure.Messaging;

public sealed class RabbitOptions
{
    public const string Section = "RabbitMq";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string CatalogExchange { get; set; } = "ecommerce.catalog";
    public string OrderingExchange { get; set; } = "ecommerce.ordering";
    public string DeadLetterExchange { get; set; } = "ecommerce.ordering.dlx";
}

public sealed class RabbitOrderEventPublisher : IOrderEventPublisher, IAsyncDisposable
{
    private readonly RabbitOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitOrderEventPublisher(IOptions<RabbitOptions> options) => _options = options.Value;

    public async Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var channel = await ChannelAsync(cancellationToken);
            var json = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var properties = new BasicProperties
            {
                Persistent = true,
                MessageId = integrationEvent.EventId.ToString(),
                Type = integrationEvent.GetType().Name,
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent
            };
            await channel.BasicPublishAsync(_options.OrderingExchange, integrationEvent.GetType().Name, false, properties, Encoding.UTF8.GetBytes(json), cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<IChannel> ChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.User,
            Password = _options.Password
        };
        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(new CreateChannelOptions(true, true, null), cancellationToken);
        await _channel.ExchangeDeclareAsync(_options.OrderingExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.DisposeAsync();
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}

public sealed class OrderEventDispatcher : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<OrderEventDispatcher> _logger;

    public OrderEventDispatcher(IServiceScopeFactory scopes, ILogger<OrderEventDispatcher> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var orders = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
                var publisher = scope.ServiceProvider.GetRequiredService<IOrderEventPublisher>();
                foreach (var pending in await orders.ListUnpublishedAsync(stoppingToken))
                {
                    await publisher.PublishAsync(pending.Event, stoppingToken);
                    await orders.ClearUnpublishedAsync(pending.OrderId, pending.Event.EventId, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Order event dispatch failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}

public sealed class CatalogEventConsumer : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IServiceScopeFactory _scopes;
    private readonly RabbitOptions _options;
    private readonly ILogger<CatalogEventConsumer> _logger;

    public CatalogEventConsumer(IServiceScopeFactory scopes, IOptions<RabbitOptions> options, ILogger<CatalogEventConsumer> logger)
    {
        _scopes = scopes;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.User,
            Password = _options.Password
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.ExchangeDeclareAsync(_options.CatalogExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
                await channel.ExchangeDeclareAsync(_options.DeadLetterExchange, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync("ordering.catalog.dlq", durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
                await channel.QueueBindAsync("ordering.catalog.dlq", _options.DeadLetterExchange, "#", cancellationToken: stoppingToken);
                var arguments = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = _options.DeadLetterExchange };
                await channel.QueueDeclareAsync("ordering.catalog", durable: true, exclusive: false, autoDelete: false, arguments: arguments, cancellationToken: stoppingToken);
                foreach (var routingKey in new[] { "ProductCreatedIntegrationEvent", "ProductUpdatedIntegrationEvent", "ProductDeletedIntegrationEvent", "ProductPriceChangedIntegrationEvent", "InventoryUpdatedIntegrationEvent" })
                    await channel.QueueBindAsync("ordering.catalog", _options.CatalogExchange, routingKey, cancellationToken: stoppingToken);

                await channel.BasicQosAsync(0, 10, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, delivery) => HandleAsync(channel, delivery, stoppingToken);
                await channel.BasicConsumeAsync("ordering.catalog", autoAck: false, consumer, stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Catalog consumer disconnected. Retrying.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        try
        {
            var json = Encoding.UTF8.GetString(delivery.Body.Span);
            using var document = JsonDocument.Parse(json);
            var eventId = document.RootElement.GetProperty("eventId").GetGuid();
            await using var scope = _scopes.CreateAsyncScope();
            var inbox = scope.ServiceProvider.GetRequiredService<IInbox>();
            if (await inbox.ExistsAsync(eventId, cancellationToken))
            {
                await channel.BasicAckAsync(delivery.DeliveryTag, false, cancellationToken);
                return;
            }

            var projection = scope.ServiceProvider.GetRequiredService<ICatalogProjection>();
            await ApplyAsync(projection, delivery.RoutingKey, json, cancellationToken);
            await inbox.TryRecordAsync(eventId, cancellationToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, false, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Catalog event {RoutingKey} failed and will be dead-lettered", delivery.RoutingKey);
            await channel.BasicNackAsync(delivery.DeliveryTag, false, false, cancellationToken);
        }
    }

    private static async Task ApplyAsync(ICatalogProjection projection, string routingKey, string json, CancellationToken cancellationToken)
    {
        switch (routingKey)
        {
            case "ProductCreatedIntegrationEvent":
                var created = JsonSerializer.Deserialize<ProductCreatedIntegrationEvent>(json, JsonOptions)!;
                await projection.ApplyProductAsync(created.AggregateId, created.Name, created.Status, created.AggregateVersion, created.Variants.Select(variant => new ProjectedVariant(variant.VariantId, variant.Sku, variant.Amount, variant.Currency, variant.IsActive, variant.Quantity, variant.ReservedQuantity)).ToArray(), cancellationToken);
                break;
            case "ProductUpdatedIntegrationEvent":
                var updated = JsonSerializer.Deserialize<ProductUpdatedIntegrationEvent>(json, JsonOptions)!;
                await projection.ApplyProductAsync(updated.AggregateId, updated.Name, updated.Status, updated.AggregateVersion, [], cancellationToken);
                break;
            case "ProductDeletedIntegrationEvent":
                var deleted = JsonSerializer.Deserialize<ProductDeletedIntegrationEvent>(json, JsonOptions)!;
                await projection.MarkDeletedAsync(deleted.AggregateId, deleted.AggregateVersion, cancellationToken);
                break;
            case "ProductPriceChangedIntegrationEvent":
                var price = JsonSerializer.Deserialize<ProductPriceChangedIntegrationEvent>(json, JsonOptions)!;
                await projection.ApplyPriceAsync(price.AggregateId, price.VariantId, price.Amount, price.Currency, price.AggregateVersion, cancellationToken);
                break;
            case "InventoryUpdatedIntegrationEvent":
                var inventory = JsonSerializer.Deserialize<InventoryUpdatedIntegrationEvent>(json, JsonOptions)!;
                await projection.ApplyInventoryAsync(inventory.VariantId, inventory.Quantity, inventory.ReservedQuantity, inventory.AggregateVersion, cancellationToken);
                break;
        }
    }
}
