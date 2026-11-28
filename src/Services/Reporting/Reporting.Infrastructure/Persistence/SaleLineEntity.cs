using Microsoft.EntityFrameworkCore;

namespace Reporting.Infrastructure.Persistence;

public sealed class SaleLineEntity
{
    public Guid OrderId { get; set; }
    public Guid VariantId { get; set; }
    public string Sku { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "";
    public int Quantity { get; set; }
}
