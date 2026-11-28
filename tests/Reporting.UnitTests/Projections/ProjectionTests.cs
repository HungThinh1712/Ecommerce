using Reporting.Domain.Projections;

namespace Reporting.UnitTests.Projections;

public class ProjectionTests
{
    [Fact]
    public void Older_product_version_does_not_replace_the_snapshot()
    {
        var variantId = Guid.CreateVersion7();
        var item = CatalogItem.Create(Guid.CreateVersion7());
        item.ApplyProduct("Gold Ring", "Active", 3, [new VariantSnapshot(variantId, "RING-1", 250m, "USD", true, 4, 1)]);

        var applied = item.ApplyProduct("Old name", "Draft", 2, [new VariantSnapshot(variantId, "RING-1", 100m, "USD", true, 9, 0)]);

        Assert.False(applied);
        Assert.Equal("Gold Ring", item.Name);
        Assert.Equal(4, item.Variants.Single().Quantity);
    }

    [Fact]
    public void Newer_inventory_survives_an_older_product_snapshot()
    {
        var variantId = Guid.CreateVersion7();
        var item = CatalogItem.Create(Guid.CreateVersion7());
        item.ApplyProduct("Gold Ring", "Active", 1, [new VariantSnapshot(variantId, "RING-1", 250m, "USD", true, 10, 0)]);
        item.ApplyInventory(variantId, 7, 2, 5);

        item.ApplyProduct("Gold Ring", "Active", 2, [new VariantSnapshot(variantId, "RING-1", 260m, "USD", true, 10, 0)]);

        var variant = item.Variants.Single();
        Assert.Equal(260m, variant.Amount);
        Assert.Equal(7, variant.Quantity);
        Assert.Equal(2, variant.ReservedQuantity);
    }

    [Fact]
    public void Confirm_arriving_before_place_keeps_confirmed_and_later_fills_lines()
    {
        var sale = Sale.Create(Guid.CreateVersion7());
        var confirmed = sale.ApplyConfirmed(Guid.CreateVersion7(), 500m, "usd", new DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc), 2);
        sale.ApplyPlaced(sale.CustomerId, 500m, "USD", new DateTime(2026, 11, 28, 3, 0, 0, DateTimeKind.Utc), 1, [new SaleLine(Guid.CreateVersion7(), "RING-1", "Gold Ring", 250m, "USD", 2)]);

        Assert.True(confirmed);
        Assert.Equal("Confirmed", sale.Status);
        Assert.Equal(500m, sale.Total);
        Assert.Equal("USD", sale.Currency);
        Assert.Equal(2, sale.Lines.Single().Quantity);
        Assert.NotNull(sale.PlacedAt);
    }

    [Fact]
    public void Cancel_does_not_overwrite_a_confirmed_sale()
    {
        var sale = Sale.Create(Guid.CreateVersion7());
        sale.ApplyPlaced(Guid.CreateVersion7(), 100m, "USD", DateTime.UtcNow, 1, [new SaleLine(Guid.CreateVersion7(), "RING-1", "Gold Ring", 100m, "USD", 1)]);
        sale.ApplyConfirmed(sale.CustomerId, 100m, "USD", DateTime.UtcNow, 2);

        var applied = sale.ApplyCancelled(sale.CustomerId, "changed my mind", DateTime.UtcNow, 2);

        Assert.False(applied);
        Assert.Equal("Confirmed", sale.Status);
    }

    [Fact]
    public void Sales_summary_counts_only_confirmed_orders_inside_the_window()
    {
        var inside = Sale.Create(Guid.CreateVersion7());
        inside.ApplyPlaced(Guid.CreateVersion7(), 500m, "USD", new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), 1, [new SaleLine(Guid.CreateVersion7(), "RING-1", "Gold Ring", 250m, "USD", 2)]);
        inside.ApplyConfirmed(inside.CustomerId, 500m, "USD", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), 2);
        var outside = Sale.Create(Guid.CreateVersion7());
        outside.ApplyConfirmed(Guid.CreateVersion7(), 80m, "USD", new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), 2);

        var summary = SalesSummary.Summarize([inside, outside], new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

        var usd = Assert.Single(summary);
        Assert.Equal(1, usd.OrderCount);
        Assert.Equal(500m, usd.Revenue);
        Assert.Equal(2, usd.Units);
    }
}
