using Ordering.Application.Orders;

namespace Ordering.Api.Contracts;

public sealed record PlaceOrderBody(IReadOnlyList<OrderLineRequest> Lines);
