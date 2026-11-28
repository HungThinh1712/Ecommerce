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
