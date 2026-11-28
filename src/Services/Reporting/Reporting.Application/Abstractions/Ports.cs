using Reporting.Domain.Projections;

namespace Reporting.Application.Abstractions;

public interface IReportReader
{
    Task<IReadOnlyList<SalesCurrencyTotal>> SalesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryRow>> InventoryAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderRow>> OrdersAsync(DateTime? fromUtc, DateTime? toUtc, string? status, CancellationToken cancellationToken);
}

public sealed record InventoryRow(Guid ProductId, string ProductName, string Status, Guid VariantId, string Sku, decimal Amount, string Currency, bool IsActive, int Quantity, int ReservedQuantity)
{
    public int Available => Quantity - ReservedQuantity;
}

public sealed record OrderRow(Guid OrderId, Guid CustomerId, string Status, decimal Total, string Currency, DateTime? PlacedAt, DateTime? ConfirmedAt, DateTime? CancelledAt, int Units);
