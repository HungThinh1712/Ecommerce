using Catalog.Domain.Common;

namespace Catalog.Domain.Events;

public sealed record VariantSnapshot(
    Guid VariantId,
    string Sku,
    decimal Amount,
    string Currency,
    int Quantity,
    int ReservedQuantity,
    bool IsActive);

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

public sealed record ProductUpdatedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    string Name,
    string Slug,
    Guid CategoryId,
    string Status,
    long Version) : IDomainEvent;

public sealed record ProductDeletedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    long Version) : IDomainEvent;

public sealed record InventoryUpdatedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    Guid VariantId,
    string Sku,
    int Quantity,
    int ReservedQuantity,
    long Version) : IDomainEvent;

public sealed record ProductPriceChangedDomainEvent(
    Guid EventId,
    DateTime OccurredAt,
    Guid ProductId,
    Guid VariantId,
    string Sku,
    decimal Amount,
    string Currency,
    long Version) : IDomainEvent;
