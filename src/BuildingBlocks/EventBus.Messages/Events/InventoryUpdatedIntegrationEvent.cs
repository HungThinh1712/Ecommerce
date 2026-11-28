namespace EventBus.Messages.Events;

public sealed record InventoryUpdatedIntegrationEvent : IntegrationEvent
{
    public Guid VariantId { get; init; }
    public string Sku { get; init; } = "";
    public int Quantity { get; init; }
    public int ReservedQuantity { get; init; }
}
