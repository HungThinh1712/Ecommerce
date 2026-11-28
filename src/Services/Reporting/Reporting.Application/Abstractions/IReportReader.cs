using Reporting.Domain.Projections;

namespace Reporting.Application.Abstractions;

public interface IReportReader
{
    Task<IReadOnlyList<SalesCurrencyTotal>> SalesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryRow>> InventoryAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderRow>> OrdersAsync(DateTime? fromUtc, DateTime? toUtc, string? status, CancellationToken cancellationToken);
}
