namespace EventBus.Messages.Events;

public sealed record ProductPriceChangedIntegrationEvent : IntegrationEvent
{
    public Guid VariantId { get; init; }
    public string Sku { get; init; } = "";
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
}
