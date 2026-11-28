namespace Reporting.Domain.Projections;

public sealed record VariantSnapshot(Guid VariantId, string Sku, decimal Amount, string Currency, bool IsActive, int Quantity, int ReservedQuantity);
