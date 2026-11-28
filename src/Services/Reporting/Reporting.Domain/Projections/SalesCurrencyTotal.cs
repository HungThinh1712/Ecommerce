namespace Reporting.Domain.Projections;

public sealed record SalesCurrencyTotal(string Currency, int OrderCount, decimal Revenue, int Units);
