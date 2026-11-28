using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Reporting.Application.Abstractions;

namespace Reporting.Infrastructure.Messaging;

public sealed class RabbitOptions
{
    public const string Section = "RabbitMq";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string CatalogExchange { get; set; } = "ecommerce.catalog";
    public string OrderingExchange { get; set; } = "ecommerce.ordering";
    public string DeadLetterExchange { get; set; } = "ecommerce.reporting.dlx";
}

public sealed class ReportingEventConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly RabbitOptions _options;
    private readonly ILogger<ReportingEventConsumer> _logger;

    public ReportingEventConsumer(IServiceScopeFactory scopes, IOptions<RabbitOptions> options, ILogger<ReportingEventConsumer> logger)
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
                await channel.ExchangeDeclareAsync(_options.OrderingExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
                await channel.ExchangeDeclareAsync(_options.DeadLetterExchange, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: stoppingToken);
                await DeclareQueueAsync(channel, "reporting.catalog", _options.CatalogExchange, ["ProductCreatedIntegrationEvent", "ProductUpdatedIntegrationEvent", "ProductDeletedIntegrationEvent", "ProductPriceChangedIntegrationEvent", "InventoryUpdatedIntegrationEvent"], stoppingToken);
                await DeclareQueueAsync(channel, "reporting.ordering", _options.OrderingExchange, ["OrderPlacedIntegrationEvent", "OrderConfirmedIntegrationEvent", "OrderCancelledIntegrationEvent"], stoppingToken);
                await channel.BasicQosAsync(0, 10, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, delivery) => HandleAsync(channel, delivery, stoppingToken);
                await channel.BasicConsumeAsync("reporting.catalog", autoAck: false, consumer, stoppingToken);
                await channel.BasicConsumeAsync("reporting.ordering", autoAck: false, consumer, stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reporting consumer disconnected. Retrying.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task DeclareQueueAsync(IChannel channel, string queue, string exchange, string[] routingKeys, CancellationToken cancellationToken)
    {
        var deadLetterQueue = queue + ".dlq";
        await channel.QueueDeclareAsync(deadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(deadLetterQueue, _options.DeadLetterExchange, "#", cancellationToken: cancellationToken);
        var arguments = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = _options.DeadLetterExchange };
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, arguments: arguments, cancellationToken: cancellationToken);
        foreach (var routingKey in routingKeys)
            await channel.QueueBindAsync(queue, exchange, routingKey, cancellationToken: cancellationToken);
    }

    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        try
        {
            var json = Encoding.UTF8.GetString(delivery.Body.Span);
            using var document = JsonDocument.Parse(json);
            var eventId = document.RootElement.GetProperty("eventId").GetGuid();
            await using var scope = _scopes.CreateAsyncScope();
            var projection = scope.ServiceProvider.GetRequiredService<IEventProjection>();
            await projection.ApplyAsync(delivery.RoutingKey, json, eventId, cancellationToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, false, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reporting event {RoutingKey} failed and will be dead-lettered", delivery.RoutingKey);
            await channel.BasicNackAsync(delivery.DeliveryTag, false, false, cancellationToken);
        }
    }
}
