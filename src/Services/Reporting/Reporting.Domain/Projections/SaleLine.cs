namespace Reporting.Domain.Projections;

public sealed class SaleLine
{
    public Guid VariantId { get; }
    public string Sku { get; }
    public string ProductName { get; }
    public decimal UnitPrice { get; }
    public string Currency { get; }
    public int Quantity { get; }

    public SaleLine(Guid variantId, string sku, string productName, decimal unitPrice, string currency, int quantity)
    {
        VariantId = variantId;
        Sku = sku;
        ProductName = productName;
        UnitPrice = unitPrice;
        Currency = currency;
        Quantity = quantity;
    }

    public decimal LineTotal => UnitPrice * Quantity;
}
