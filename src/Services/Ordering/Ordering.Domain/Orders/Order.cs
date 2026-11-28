namespace Ordering.Domain.Orders;

public enum OrderStatus
{
    Pending = 0,
    Placed = 1,
    Confirmed = 2,
    Cancelled = 3,
    Failed = 4
}

public sealed class OrderLine
{
    private OrderLine()
    {
    }

    public Guid VariantId { get; private set; }
    public Guid ReservationId { get; private set; }
    public string Sku { get; private set; } = "";
    public string ProductName { get; private set; } = "";
    public decimal UnitPrice { get; private set; }
    public string Currency { get; private set; } = "";
    public int Quantity { get; private set; }
    public bool PriceCaptured { get; private set; }

    public decimal LineTotal => UnitPrice * Quantity;

    internal static OrderLine Request(Guid variantId, int quantity, Guid reservationId)
    {
        if (variantId == Guid.Empty)
            throw new OrderRuleException("order.variant", "A variant is required.");
        if (quantity <= 0)
            throw new OrderRuleException("order.quantity", "Quantity must be greater than zero.");
        if (reservationId == Guid.Empty)
            throw new OrderRuleException("order.reservation", "A reservation id is required.");

        return new OrderLine
        {
            VariantId = variantId,
            ReservationId = reservationId,
            Quantity = quantity
        };
    }

    internal void Capture(string sku, string productName, decimal unitPrice, string currency)
    {
        if (PriceCaptured)
            throw new OrderRuleException("order.snapshot", "The line price was already captured.");
        if (string.IsNullOrWhiteSpace(sku))
            throw new OrderRuleException("order.sku", "SKU is required on the price snapshot.");
        if (unitPrice <= 0)
            throw new OrderRuleException("order.price", "Checkout price must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new OrderRuleException("order.currency", "Currency must be a 3-letter ISO code.");

        Sku = sku.Trim();
        ProductName = string.IsNullOrWhiteSpace(productName) ? sku.Trim() : productName.Trim();
        UnitPrice = unitPrice;
        Currency = currency.Trim().ToUpperInvariant();
        PriceCaptured = true;
    }

    internal static OrderLine Restore(Guid variantId, Guid reservationId, string sku, string productName, decimal unitPrice, string currency, int quantity, bool priceCaptured) =>
        new()
        {
            VariantId = variantId,
            ReservationId = reservationId,
            Sku = sku,
            ProductName = productName,
            UnitPrice = unitPrice,
            Currency = currency,
            Quantity = quantity,
            PriceCaptured = priceCaptured
        };
}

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
            throw new OrderRuleException("order.customer", "Customer is required.");
        if (lines.Count is < 1 or > 20)
            throw new OrderRuleException("order.lines", "An order must contain between 1 and 20 lines.");
        if (lines.Select(line => line.VariantId).Distinct().Count() != lines.Count)
            throw new OrderRuleException("order.duplicate_variant", "Each variant can appear only once on an order.");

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
            ?? throw new OrderRuleException("order.line", "Reservation was not found on this order.");
        line.Capture(sku, productName, unitPrice, currency);
        if (string.IsNullOrEmpty(Currency))
            Currency = line.Currency;
        else if (!string.Equals(Currency, line.Currency, StringComparison.Ordinal))
            throw new OrderRuleException("order.currency_mix", "Every line must use the same currency.");

        UpdatedAt = utcNow;
    }

    public void MarkPlaced(DateTime utcNow)
    {
        EnsureStatus(OrderStatus.Pending);
        if (_lines.Any(line => !line.PriceCaptured))
            throw new OrderRuleException("order.price_missing", "Every line needs a catalog price before the order can be placed.");

        Total = _lines.Sum(line => line.LineTotal);
        Status = OrderStatus.Placed;
        UpdatedAt = utcNow;
    }

    public void MarkFailed(string reason, DateTime utcNow)
    {
        if (Status is OrderStatus.Confirmed or OrderStatus.Cancelled)
            throw new OrderRuleException("order.state", "This order can no longer be failed.");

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
            throw new OrderRuleException("order.cancel", "Only a placed order can be cancelled.");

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
            throw new OrderRuleException("order.state", $"Order is {Status} and cannot continue this step.");
    }
}

public sealed class OrderRuleException : Exception
{
    public string Code { get; }

    public OrderRuleException(string code, string message) : base(message) => Code = code;
}
