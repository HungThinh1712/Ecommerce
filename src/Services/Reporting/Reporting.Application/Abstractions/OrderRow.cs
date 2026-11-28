using Reporting.Domain.Projections;

namespace Reporting.Application.Abstractions;

public sealed record OrderRow(Guid OrderId, Guid CustomerId, string Status, decimal Total, string Currency, DateTime? PlacedAt, DateTime? ConfirmedAt, DateTime? CancelledAt, int Units);
