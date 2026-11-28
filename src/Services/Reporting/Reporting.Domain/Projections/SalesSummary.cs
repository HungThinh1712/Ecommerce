namespace Reporting.Domain.Projections;

public static class SalesSummary
{
    public static IReadOnlyList<SalesCurrencyTotal> Summarize(IEnumerable<Sale> sales, DateTime fromUtc, DateTime toUtc)
    {
        return sales
            .Where(sale => sale.Status == "Confirmed" && sale.ConfirmedAt is not null && sale.ConfirmedAt >= fromUtc && sale.ConfirmedAt < toUtc)
            .GroupBy(sale => sale.Currency)
            .Select(group => new SalesCurrencyTotal(
                group.Key,
                group.Count(),
                group.Sum(sale => sale.Total),
                group.Sum(sale => sale.Lines.Sum(line => line.Quantity))))
            .OrderBy(total => total.Currency)
            .ToArray();
    }
}
