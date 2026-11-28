using MongoDB.Driver;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Persistence;

public sealed class VariantProjectionDocument
{
    public Guid VariantId { get; set; }
    public string Sku { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "";
    public bool IsActive { get; set; }
    public int Quantity { get; set; }
    public int ReservedQuantity { get; set; }
    public long InventoryVersion { get; set; }
}
