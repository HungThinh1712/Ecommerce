namespace EventBus.Messages.Events;

public sealed record OrderCancelledIntegrationEvent : IntegrationEvent
{
    public Guid CustomerId { get; init; }
    public string Reason { get; init; } = "";
}
