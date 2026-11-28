using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Catalog;

public sealed class ProductVariant
{
    private ProductVariant()
    {
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Sku Sku { get; private set; }
    public string Name { get; private set; } = null!;
    public Money Price { get; private set; }
    public bool IsActive { get; private set; }
    public Inventory Inventory { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    internal static ProductVariant Create(Guid productId, Sku sku, string name, Money price, int quantity, DateTime utcNow)
    {
        var variantName = RequireName(name);
        var id = Guid.CreateVersion7();
        return new ProductVariant
        {
            Id = id,
            ProductId = productId,
            Sku = sku,
            Name = variantName,
            Price = price,
            IsActive = true,
            Inventory = Inventory.Create(id, quantity, utcNow),
            CreatedAt = utcNow
        };
    }

    internal bool Rename(string name, DateTime utcNow)
    {
        var variantName = RequireName(name);
        if (Name == variantName)
            return false;

        Name = variantName;
        UpdatedAt = utcNow;
        return true;
    }

    internal bool ChangePrice(Money price, DateTime utcNow)
    {
        if (Price == price)
            return false;

        Price = price;
        UpdatedAt = utcNow;
        return true;
    }

    internal void SetActive(bool isActive, DateTime utcNow)
    {
        if (IsActive == isActive)
            return;

        IsActive = isActive;
        UpdatedAt = utcNow;
    }

    internal void AdjustStock(int quantity, DateTime utcNow) => Inventory.AdjustOnHand(quantity, utcNow);

    private static string RequireName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(CatalogErrors.VariantName, "Variant name is required.");

        var trimmed = name.Trim();
        if (trimmed.Length > 200)
            throw new DomainException(CatalogErrors.VariantNameLength, "Variant name cannot exceed 200 characters.");

        return trimmed;
    }
}
