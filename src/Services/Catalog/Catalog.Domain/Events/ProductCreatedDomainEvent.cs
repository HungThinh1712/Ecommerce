using Catalog.Domain.Common;

namespace Catalog.Domain.Events;

public sealed record ProductCreatedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    string Name,
    string Slug,
    Guid CategoryId,
    string Status,
    long Version,
    IReadOnlyList<VariantSnapshot> Variants) : IDomainEvent;
