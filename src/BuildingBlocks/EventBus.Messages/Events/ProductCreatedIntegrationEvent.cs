namespace EventBus.Messages.Events;

public sealed record ProductCreatedIntegrationEvent : IntegrationEvent
{
    public string Name { get; init; } = "";
    public string Slug { get; init; } = "";
    public Guid CategoryId { get; init; }
    public string Status { get; init; } = "";
    public IReadOnlyList<ProductVariantContract> Variants { get; init; } = [];
}
