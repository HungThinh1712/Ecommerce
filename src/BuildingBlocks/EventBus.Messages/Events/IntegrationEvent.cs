namespace EventBus.Messages.Events;

public abstract record IntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid AggregateId { get; init; }
    public long AggregateVersion { get; init; }
}
