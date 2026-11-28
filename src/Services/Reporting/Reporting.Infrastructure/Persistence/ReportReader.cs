using Microsoft.EntityFrameworkCore;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Infrastructure.Persistence;

public sealed class ReportReader : IReportReader
{
    private readonly ReportingDbContext _db;

    public ReportReader(ReportingDbContext db) => _db = db;

    public async Task<IReadOnlyList<SalesCurrencyTotal>> SalesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var sales = await _db.Sales.AsNoTracking()
            .Include(sale => sale.Lines)
            .Where(sale => sale.Status == "Confirmed" && sale.ConfirmedAt >= fromUtc && sale.ConfirmedAt < toUtc)
            .ToListAsync(cancellationToken);

        return SalesSummary.Summarize(sales.Select(sale => Sale.Restore(
            sale.OrderId,
            sale.CustomerId,
            sale.Status,
            sale.Total,
            sale.Currency,
            sale.CancelReason,
            sale.PlacedAt,
            sale.ConfirmedAt,
            sale.CancelledAt,
            sale.Version,
            sale.Lines.Select(line => new SaleLine(line.VariantId, line.Sku, line.ProductName, line.UnitPrice, line.Currency, line.Quantity)))), fromUtc, toUtc);
    }

    public async Task<IReadOnlyList<InventoryRow>> InventoryAsync(CancellationToken cancellationToken)
    {
        var items = await _db.CatalogItems.AsNoTracking()
            .Include(item => item.Variants)
            .Where(item => item.Status != "Deleted")
            .ToListAsync(cancellationToken);

        return items
            .SelectMany(item => item.Variants.Select(variant => new InventoryRow(
                item.ProductId,
                item.Name,
                item.Status,
                variant.VariantId,
                variant.Sku,
                variant.Amount,
                variant.Currency,
                variant.IsActive,
                variant.Quantity,
                variant.ReservedQuantity)))
            .OrderBy(row => row.ProductName)
            .ThenBy(row => row.Sku)
            .ToArray();
    }

    public async Task<IReadOnlyList<OrderRow>> OrdersAsync(DateTime? fromUtc, DateTime? toUtc, string? status, CancellationToken cancellationToken)
    {
        var query = _db.Sales.AsNoTracking().Include(sale => sale.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(sale => sale.Status == status);
        if (fromUtc is not null)
            query = query.Where(sale => (sale.ConfirmedAt ?? sale.PlacedAt ?? sale.CancelledAt) >= fromUtc);
        if (toUtc is not null)
            query = query.Where(sale => (sale.ConfirmedAt ?? sale.PlacedAt ?? sale.CancelledAt) < toUtc);

        var sales = await query
            .OrderByDescending(sale => sale.ConfirmedAt ?? sale.PlacedAt ?? sale.CancelledAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        return sales.Select(sale => new OrderRow(
            sale.OrderId,
            sale.CustomerId,
            sale.Status,
            sale.Total,
            sale.Currency,
            sale.PlacedAt,
            sale.ConfirmedAt,
            sale.CancelledAt,
            sale.Lines.Sum(line => line.Quantity))).ToArray();
    }
}
