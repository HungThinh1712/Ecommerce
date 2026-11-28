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
