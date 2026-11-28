namespace Catalog.Application.Catalog;

public sealed record ReservationResult(
    Guid ReservationId,
    Guid VariantId,
    string Sku,
    decimal UnitPrice,
    string Currency,
    int Quantity,
    string Status);
