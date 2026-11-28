using Reporting.Domain.Projections;

namespace Reporting.Application.Abstractions;

public sealed record InventoryRow(Guid ProductId, string ProductName, string Status, Guid VariantId, string Sku, decimal Amount, string Currency, bool IsActive, int Quantity, int ReservedQuantity)
{
    public int Available => Quantity - ReservedQuantity;
}
