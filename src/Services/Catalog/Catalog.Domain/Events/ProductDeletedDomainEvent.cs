using Catalog.Domain.Common;

namespace Catalog.Domain.Events;

public sealed record ProductDeletedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    long Version) : IDomainEvent;
