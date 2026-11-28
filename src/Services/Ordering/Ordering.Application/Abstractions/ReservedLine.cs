using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public sealed record ReservedLine(Guid ReservationId, Guid VariantId, string Sku, decimal UnitPrice, string Currency, int Quantity);
