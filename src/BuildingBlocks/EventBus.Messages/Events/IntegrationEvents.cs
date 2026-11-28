namespace EventBus.Messages.Events;

public abstract record IntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid AggregateId { get; init; }
    public long AggregateVersion { get; init; }
}

public sealed record ProductCreatedIntegrationEvent : IntegrationEvent
{
    public string Name { get; init; } = "";
    public string Slug { get; init; } = "";
    public Guid CategoryId { get; init; }
    public string Status { get; init; } = "";
    public IReadOnlyList<ProductVariantContract> Variants { get; init; } = [];
}

public sealed record ProductUpdatedIntegrationEvent : IntegrationEvent
{
    public string Name { get; init; } = "";
    public string Slug { get; init; } = "";
    public Guid CategoryId { get; init; }
    public string Status { get; init; } = "";
}

public sealed record ProductDeletedIntegrationEvent : IntegrationEvent;

public sealed record ProductPriceChangedIntegrationEvent : IntegrationEvent
{
    public Guid VariantId { get; init; }
    public string Sku { get; init; } = "";
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
}

public sealed record InventoryUpdatedIntegrationEvent : IntegrationEvent
{
    public Guid VariantId { get; init; }
    public string Sku { get; init; } = "";
    public int Quantity { get; init; }
    public int ReservedQuantity { get; init; }
}

public sealed record ProductVariantContract(
    Guid VariantId,
    string Sku,
    decimal Amount,
    string Currency,
    int Quantity,
    int ReservedQuantity,
    bool IsActive);
