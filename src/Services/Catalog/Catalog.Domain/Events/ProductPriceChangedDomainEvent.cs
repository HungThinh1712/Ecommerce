using Catalog.Domain.Common;

namespace Catalog.Domain.Events;

public sealed record ProductPriceChangedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    Guid VariantId,
    string Sku,
    decimal Amount,
    string Currency,
    long Version) : IDomainEvent;
