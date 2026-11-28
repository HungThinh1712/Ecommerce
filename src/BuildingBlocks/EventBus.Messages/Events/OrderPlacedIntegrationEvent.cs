namespace EventBus.Messages.Events;

public sealed record OrderPlacedIntegrationEvent : IntegrationEvent
{
    public Guid CustomerId { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = "";
    public IReadOnlyList<OrderLineContract> Lines { get; init; } = [];
}
