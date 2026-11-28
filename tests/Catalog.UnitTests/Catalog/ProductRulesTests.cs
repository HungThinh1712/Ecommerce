using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Security;
using Catalog.Domain.ValueObjects;

namespace Catalog.UnitTests.Catalog;

public class ProductRulesTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Money_rejects_more_than_two_decimal_places_and_normalizes_currency()
    {
        var money = new Money(199.50m, "usd");
        Assert.Equal(199.50m, money.Amount);
        Assert.Equal("USD", money.Currency);
        Assert.Throws<DomainException>(() => new Money(199.505m, "USD"));
        Assert.Throws<DomainException>(() => new Money(0m, "USD"));
    }

    [Fact]
    public void Sku_is_normalized_and_slug_comes_from_the_name()
    {
        Assert.Equal("RING-18K", new Sku(" ring-18k ").Value);
        Assert.Equal("gold-ring", Slug.FromName("Gold Ring").Value);
        Assert.Throws<DomainException>(() => new Sku("bad sku"));
    }

    [Fact]
    public void Product_requires_an_active_variant_before_publication()
    {
        var product = Product.Create("Gold Ring", Slug.FromName("Gold Ring"), null, null, Guid.CreateVersion7(), Now);

        var exception = Assert.Throws<DomainException>(() => product.ChangeStatus(ProductStatus.Active, Now));
        Assert.Equal("product.activation", exception.Code);

        product.AddVariant(new Sku("RING-1"), "Size 6", new Money(250m, "USD"), 1, Now, announce: false);
        product.ChangeStatus(ProductStatus.Active, Now);
        product.ChangeStatus(ProductStatus.Archived, Now);

        Assert.Throws<DomainException>(() => product.UpdateDetails("Changed", product.Slug, null, null, product.CategoryId, Now));
    }

    [Fact]
    public void Archived_product_can_be_soft_deleted_and_releases_its_slug()
    {
        var product = Product.Create("Gold Ring", Slug.FromName("Gold Ring"), null, null, Guid.CreateVersion7(), Now);
        product.ChangeStatus(ProductStatus.Archived, Now);
        var original = product.Slug.Value;

        product.SoftDelete(Now);

        Assert.True(product.IsDeleted);
        Assert.NotEqual(original, product.Slug.Value);
    }

    [Fact]
    public void Only_one_customer_can_reserve_the_last_unit()
    {
        var product = Product.Create("Gold Ring", Slug.FromName("Gold Ring"), null, null, Guid.CreateVersion7(), Now);
        var variant = product.AddVariant(new Sku("RING-1"), "Size 6", new Money(250m, "USD"), 1, Now, announce: false);

        variant.Inventory.Reserve(1, Now);

        Assert.Equal(0, variant.Inventory.Available);
        Assert.Throws<InsufficientStockException>(() => variant.Inventory.Reserve(1, Now));
    }

    [Fact]
    public void Status_transitions_follow_the_catalog_lifecycle()
    {
        Assert.True(Product.CanTransition(ProductStatus.Draft, ProductStatus.Active));
        Assert.True(Product.CanTransition(ProductStatus.Active, ProductStatus.Inactive));
        Assert.True(Product.CanTransition(ProductStatus.Inactive, ProductStatus.Active));
        Assert.False(Product.CanTransition(ProductStatus.Archived, ProductStatus.Active));
        Assert.False(Product.CanTransition(ProductStatus.Draft, ProductStatus.Inactive));
    }

    [Fact]
    public void Admin_has_every_permission_and_customers_can_only_read_products()
    {
        Assert.Equal(Permissions.All, Permissions.For(UserRole.Admin));
        Assert.Equal([Permissions.ProductRead], Permissions.For(UserRole.Customer));
        Assert.DoesNotContain(Permissions.InventoryUpdate, Permissions.For(UserRole.ProductManager));
        Assert.Contains(Permissions.InventoryUpdate, Permissions.For(UserRole.InventoryManager));
    }
}
