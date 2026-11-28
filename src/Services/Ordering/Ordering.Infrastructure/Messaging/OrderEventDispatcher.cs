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
