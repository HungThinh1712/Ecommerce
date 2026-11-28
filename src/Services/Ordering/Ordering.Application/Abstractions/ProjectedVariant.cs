using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public sealed record ProjectedVariant(Guid VariantId, string Sku, decimal Amount, string Currency, bool IsActive, int Quantity, int ReservedQuantity);
