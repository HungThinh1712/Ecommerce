using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public sealed record KnownVariant(Guid ProductId, string ProductName, string Status, Guid VariantId, string Sku, bool IsActive);
