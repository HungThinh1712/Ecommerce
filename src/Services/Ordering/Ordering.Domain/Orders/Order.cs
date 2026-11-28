using Ordering.Domain.Constants;

namespace Ordering.Domain.Orders;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public string Currency { get; private set; } = "";
    public decimal Total { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines;

    public static Order Begin(Guid customerId, IReadOnlyList<(Guid VariantId, int Quantity, Guid ReservationId)> lines, DateTime utcNow)
    {
        if (customerId == Guid.Empty)
            throw new OrderRuleException(OrderingErrors.Customer, "Customer is required.");
        if (lines.Count is < 1 or > 20)
            throw new OrderRuleException(OrderingErrors.Lines, "An order must contain between 1 and 20 lines.");
        if (lines.Select(line => line.VariantId).Distinct().Count() != lines.Count)
            throw new OrderRuleException(OrderingErrors.DuplicateVariant, "Each variant can appear only once on an order.");

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            CreatedAt = utcNow
        };
        foreach (var line in lines)
            order._lines.Add(OrderLine.Request(line.VariantId, line.Quantity, line.ReservationId));
        return order;
    }

    public void CapturePrice(Guid reservationId, string sku, string productName, decimal unitPrice, string currency, DateTime utcNow)
    {
        EnsureStatus(OrderStatus.Pending);
        var line = _lines.FirstOrDefault(item => item.ReservationId == reservationId)
            ?? throw new OrderRuleException(OrderingErrors.Line, "Reservation was not found on this order.");
        line.Capture(sku, productName, unitPrice, currency);
        if (string.IsNullOrEmpty(Currency))
            Currency = line.Currency;
        else if (!string.Equals(Currency, line.Currency, StringComparison.Ordinal))
            throw new OrderRuleException(OrderingErrors.CurrencyMix, "Every line must use the same currency.");

        UpdatedAt = utcNow;
    }

    public void MarkPlaced(DateTime utcNow)
    {
        EnsureStatus(OrderStatus.Pending);
        if (_lines.Any(line => !line.PriceCaptured))
            throw new OrderRuleException(OrderingErrors.PriceMissing, "Every line needs a catalog price before the order can be placed.");

        Total = _lines.Sum(line => line.LineTotal);
        Status = OrderStatus.Placed;
        UpdatedAt = utcNow;
    }

    public void MarkFailed(string reason, DateTime utcNow)
    {
        if (Status is OrderStatus.Confirmed or OrderStatus.Cancelled)
            throw new OrderRuleException(OrderingErrors.State, "This order can no longer be failed.");

        Status = OrderStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Checkout failed." : reason.Trim();
        UpdatedAt = utcNow;
    }

    public void Confirm(DateTime utcNow)
    {
        EnsureStatus(OrderStatus.Placed);
        Status = OrderStatus.Confirmed;
        UpdatedAt = utcNow;
    }

    public void Cancel(string reason, DateTime utcNow)
    {
        if (Status == OrderStatus.Cancelled)
            return;
        if (Status is not (OrderStatus.Placed or OrderStatus.Pending or OrderStatus.Failed))
            throw new OrderRuleException(OrderingErrors.Cancel, "Only a placed order can be cancelled.");

        Status = OrderStatus.Cancelled;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Cancelled." : reason.Trim();
        UpdatedAt = utcNow;
    }

    internal static Order Restore(
        Guid id,
        Guid customerId,
        OrderStatus status,
        string currency,
        decimal total,
        string? failureReason,
        DateTime createdAt,
        DateTime? updatedAt,
        IReadOnlyList<OrderLine> lines)
    {
        var order = new Order
        {
            Id = id,
            CustomerId = customerId,
            Status = status,
            Currency = currency,
            Total = total,
            FailureReason = failureReason,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };
        order._lines.AddRange(lines);
        return order;
    }

    private void EnsureStatus(OrderStatus expected)
    {
        if (Status != expected)
            throw new OrderRuleException(OrderingErrors.State, $"Order is {Status} and cannot continue this step.");
    }
}
