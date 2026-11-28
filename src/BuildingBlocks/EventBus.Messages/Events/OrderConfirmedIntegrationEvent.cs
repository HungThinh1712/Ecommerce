namespace EventBus.Messages.Events;

public sealed record OrderConfirmedIntegrationEvent : IntegrationEvent
{
    public Guid CustomerId { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = "";
}
