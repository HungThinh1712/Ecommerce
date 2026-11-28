using Catalog.Domain.Common;

namespace Catalog.Domain.Events;

public sealed record InventoryUpdatedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    Guid VariantId,
    string Sku,
    int Quantity,
    int ReservedQuantity,
    long Version) : IDomainEvent;
