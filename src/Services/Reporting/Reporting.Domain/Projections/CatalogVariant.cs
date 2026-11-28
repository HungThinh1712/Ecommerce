namespace Reporting.Domain.Projections;

public sealed class CatalogVariant
{
    public Guid VariantId { get; }
    public string Sku { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public bool IsActive { get; private set; }
    public int Quantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public long InventoryVersion { get; private set; }

    public CatalogVariant(Guid variantId, string sku, decimal amount, string currency, bool isActive, int quantity, int reservedQuantity, long inventoryVersion)
    {
        VariantId = variantId;
        Sku = sku;
        Amount = amount;
        Currency = currency;
        IsActive = isActive;
        Quantity = quantity;
        ReservedQuantity = reservedQuantity;
        InventoryVersion = inventoryVersion;
    }

    public void ApplyCommercial(string sku, decimal amount, string currency, bool isActive)
    {
        Sku = sku;
        Amount = amount;
        Currency = currency;
        IsActive = isActive;
    }

    public bool ApplyInventory(int quantity, int reservedQuantity, long version)
    {
        if (InventoryVersion > version)
            return false;

        Quantity = quantity;
        ReservedQuantity = reservedQuantity;
        InventoryVersion = version;
        return true;
    }

    public bool ApplyPrice(decimal amount, string currency, long version)
    {
        if (InventoryVersion > version && Amount == amount && Currency == currency)
            return false;

        Amount = amount;
        Currency = currency;
        return true;
    }
}
