namespace Reporting.Domain.Projections;

public sealed record VariantSnapshot(Guid VariantId, string Sku, decimal Amount, string Currency, bool IsActive, int Quantity, int ReservedQuantity);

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

public sealed class CatalogItem
{
    private readonly List<CatalogVariant> _variants = [];

    private CatalogItem(Guid productId) => ProductId = productId;

    public Guid ProductId { get; }
    public string Name { get; private set; } = "";
    public string Status { get; private set; } = "";
    public long Version { get; private set; }
    public IReadOnlyList<CatalogVariant> Variants => _variants;

    public static CatalogItem Create(Guid productId) => new(productId);

    public static CatalogItem Restore(Guid productId, string name, string status, long version, IEnumerable<CatalogVariant> variants)
    {
        var item = new CatalogItem(productId)
        {
            Name = name,
            Status = status,
            Version = version
        };
        item._variants.AddRange(variants);
        return item;
    }

    public bool ApplyProduct(string name, string status, long version, IReadOnlyList<VariantSnapshot> variants)
    {
        if (Version > version)
            return false;

        Name = name;
        Status = status;
        Version = version;
        if (variants.Count == 0)
            return true;

        var previous = _variants.ToDictionary(variant => variant.VariantId);
        _variants.Clear();
        foreach (var incoming in variants)
        {
            if (previous.TryGetValue(incoming.VariantId, out var existing) && existing.InventoryVersion > version)
            {
                existing.ApplyCommercial(incoming.Sku, incoming.Amount, incoming.Currency, incoming.IsActive);
                _variants.Add(existing);
                continue;
            }

            _variants.Add(new CatalogVariant(incoming.VariantId, incoming.Sku, incoming.Amount, incoming.Currency, incoming.IsActive, incoming.Quantity, incoming.ReservedQuantity, version));
        }

        return true;
    }

    public bool ApplyPrice(Guid variantId, decimal amount, string currency, long version)
    {
        if (Version > version)
            return false;

        var variant = _variants.FirstOrDefault(item => item.VariantId == variantId);
        if (variant is null)
            return false;

        variant.ApplyPrice(amount, currency, version);
        Version = version;
        return true;
    }

    public bool ApplyInventory(Guid variantId, int quantity, int reservedQuantity, long version)
    {
        var variant = _variants.FirstOrDefault(item => item.VariantId == variantId);
        if (variant is null)
            return false;

        return variant.ApplyInventory(quantity, reservedQuantity, version);
    }

    public bool MarkDeleted(long version)
    {
        if (Version > version)
            return false;

        Status = "Deleted";
        Version = version;
        return true;
    }
}
