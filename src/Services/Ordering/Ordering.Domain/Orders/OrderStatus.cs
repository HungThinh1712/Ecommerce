namespace Ordering.Domain.Orders;

public enum OrderStatus
{
    Pending = 0,
    Placed = 1,
    Confirmed = 2,
    Cancelled = 3,
    Failed = 4
}
