using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Domain.Common;
using Catalog.Domain.Events;
using Catalog.Infrastructure.Persistence;
using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Catalog.Infrastructure.Messaging;

public sealed class OutboxWriter : IOutboxWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly CatalogDbContext _db;

    public OutboxWriter(CatalogDbContext db) => _db = db;

    public void Enqueue<TEvent>(TEvent integrationEvent) where TEvent : IntegrationEvent =>
        _db.OutboxMessages.Add(Create(integrationEvent));

    public static void AddDomainEvents(CatalogDbContext db, IIntegrationEventMapper mapper)
    {
        var aggregates = db.ChangeTracker.Entries<AggregateRoot>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.DomainEvents.Count > 0)
            .ToArray();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
                db.OutboxMessages.Add(Create(mapper.Map(domainEvent)));

            aggregate.ClearDomainEvents();
        }
    }

    public static OutboxMessage Create(IntegrationEvent integrationEvent)
    {
        var now = DateTime.UtcNow;
        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            EventId = integrationEvent.EventId,
            Type = integrationEvent.GetType().Name,
            Payload = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), JsonOptions),
            AggregateId = integrationEvent.AggregateId,
            AggregateVersion = integrationEvent.AggregateVersion,
            OccurredAt = integrationEvent.OccurredAt == default ? now : integrationEvent.OccurredAt,
            NextAttemptAt = now,
            Status = OutboxMessageStatus.Pending
        };
    }
}
