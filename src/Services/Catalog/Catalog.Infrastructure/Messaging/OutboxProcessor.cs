using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Catalog.Infrastructure.Messaging;

public sealed class OutboxProcessor : BackgroundService
{
    private const int MaxAttempts = 8;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(IServiceScopeFactory scopes, ILogger<OutboxProcessor> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var published = false;
            try
            {
                published = await PublishBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox publisher failed");
            }

            await Task.Delay(published ? TimeSpan.FromMilliseconds(250) : TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task<bool> PublishBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Persistence.CatalogDbContext>();
        var bus = scope.ServiceProvider.GetRequiredService<IEventBus>();
        var now = DateTime.UtcNow;
        var messages = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            db.OutboxMessages
                .Where(message => message.Status == OutboxMessageStatus.Pending && message.NextAttemptAt <= now)
                .OrderBy(message => message.OccurredAt)
                .Take(20),
            cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await bus.PublishAsync(message, cancellationToken);
                message.Status = OutboxMessageStatus.Processed;
                message.ProcessedAt = DateTime.UtcNow;
                message.LastError = null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.AttemptCount++;
                message.LastError = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                if (message.AttemptCount >= MaxAttempts)
                {
                    message.Status = OutboxMessageStatus.Failed;
                    _logger.LogError(ex, "Outbox message {EventId} moved to the failed state after {Attempts} attempts", message.EventId, message.AttemptCount);
                }
                else
                {
                    var seconds = Math.Min(300, Math.Pow(2, message.AttemptCount));
                    message.NextAttemptAt = DateTime.UtcNow.AddSeconds(seconds);
                    _logger.LogWarning(ex, "Outbox message {EventId} will retry at {NextAttempt}", message.EventId, message.NextAttemptAt);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return messages.Count > 0;
    }
}
