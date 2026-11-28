using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Domain.Common;
using Catalog.Domain.Events;
using Catalog.Infrastructure.Persistence;
using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Catalog.Infrastructure.Messaging;

public enum OutboxMessageStatus
{
    Pending = 0,
    Processed = 1,
    Failed = 2
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public Guid AggregateId { get; set; }
    public long AggregateVersion { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime NextAttemptAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public OutboxMessageStatus Status { get; set; }
}

public interface IIntegrationEventMapper
{
    IntegrationEvent Map(IDomainEvent domainEvent);
}

public sealed class IntegrationEventMapper : IIntegrationEventMapper
{
    public IntegrationEvent Map(IDomainEvent domainEvent) => domainEvent switch
    {
        ProductCreatedDomainEvent created => new ProductCreatedIntegrationEvent
        {
            EventId = created.EventId,
            OccurredAt = created.OccurredAt,
            AggregateId = created.ProductId,
            AggregateVersion = created.Version,
            Name = created.Name,
            Slug = created.Slug,
            CategoryId = created.CategoryId,
            Status = created.Status,
            Variants = created.Variants.Select(variant => new ProductVariantContract(variant.VariantId, variant.Sku, variant.Amount, variant.Currency, variant.Quantity, variant.ReservedQuantity, variant.IsActive)).ToArray()
        },
        ProductUpdatedDomainEvent updated => new ProductUpdatedIntegrationEvent
        {
            EventId = updated.EventId,
            OccurredAt = updated.OccurredAt,
            AggregateId = updated.ProductId,
            AggregateVersion = updated.Version,
            Name = updated.Name,
            Slug = updated.Slug,
            CategoryId = updated.CategoryId,
            Status = updated.Status
        },
        ProductDeletedDomainEvent deleted => new ProductDeletedIntegrationEvent
        {
            EventId = deleted.EventId,
            OccurredAt = deleted.OccurredAt,
            AggregateId = deleted.ProductId,
            AggregateVersion = deleted.Version
        },
        ProductPriceChangedDomainEvent price => new ProductPriceChangedIntegrationEvent
        {
            EventId = price.EventId,
            OccurredAt = price.OccurredAt,
            AggregateId = price.ProductId,
            AggregateVersion = price.Version,
            VariantId = price.VariantId,
            Sku = price.Sku,
            Amount = price.Amount,
            Currency = price.Currency
        },
        InventoryUpdatedDomainEvent inventory => new InventoryUpdatedIntegrationEvent
        {
            EventId = inventory.EventId,
            OccurredAt = inventory.OccurredAt,
            AggregateId = inventory.ProductId,
            AggregateVersion = inventory.Version,
            VariantId = inventory.VariantId,
            Sku = inventory.Sku,
            Quantity = inventory.Quantity,
            ReservedQuantity = inventory.ReservedQuantity
        },
        _ => throw new InvalidOperationException($"No integration event mapping exists for {domainEvent.GetType().Name}.")
    };
}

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

public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    private readonly IIntegrationEventMapper _mapper;

    public OutboxInterceptor(IIntegrationEventMapper mapper) => _mapper = mapper;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is CatalogDbContext context)
            OutboxWriter.AddDomainEvents(context, _mapper);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
