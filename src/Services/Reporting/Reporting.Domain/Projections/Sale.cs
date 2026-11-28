namespace Reporting.Domain.Projections;

public sealed class SaleLine
{
    public Guid VariantId { get; }
    public string Sku { get; }
    public string ProductName { get; }
    public decimal UnitPrice { get; }
    public string Currency { get; }
    public int Quantity { get; }

    public SaleLine(Guid variantId, string sku, string productName, decimal unitPrice, string currency, int quantity)
    {
        VariantId = variantId;
        Sku = sku;
        ProductName = productName;
        UnitPrice = unitPrice;
        Currency = currency;
        Quantity = quantity;
    }

    public decimal LineTotal => UnitPrice * Quantity;
}

public sealed class Sale
{
    private readonly List<SaleLine> _lines = [];

    private Sale(Guid orderId) => OrderId = orderId;

    public Guid OrderId { get; }
    public Guid CustomerId { get; private set; }
    public string Status { get; private set; } = "";
    public decimal Total { get; private set; }
    public string Currency { get; private set; } = "";
    public string? CancelReason { get; private set; }
    public DateTime? PlacedAt { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public long Version { get; private set; }
    public IReadOnlyList<SaleLine> Lines => _lines;

    public static Sale Create(Guid orderId) => new(orderId);

    public static Sale Restore(
        Guid orderId,
        Guid customerId,
        string status,
        decimal total,
        string currency,
        string? cancelReason,
        DateTime? placedAt,
        DateTime? confirmedAt,
        DateTime? cancelledAt,
        long version,
        IEnumerable<SaleLine> lines)
    {
        var sale = new Sale(orderId)
        {
            CustomerId = customerId,
            Status = status,
            Total = total,
            Currency = currency,
            CancelReason = cancelReason,
            PlacedAt = placedAt,
            ConfirmedAt = confirmedAt,
            CancelledAt = cancelledAt,
            Version = version
        };
        sale._lines.AddRange(lines);
        return sale;
    }

    public void ApplyPlaced(Guid customerId, decimal total, string currency, DateTime occurredAt, long version, IReadOnlyList<SaleLine> lines)
    {
        CustomerId = customerId;
        if (Total == 0)
            Total = total;
        if (string.IsNullOrEmpty(Currency))
            Currency = currency.Trim().ToUpperInvariant();
        if (_lines.Count == 0)
            _lines.AddRange(lines);
        if (Status is "" or "Placed")
        {
            Status = "Placed";
            PlacedAt = occurredAt;
        }
        else if (PlacedAt is null)
        {
            PlacedAt = occurredAt;
        }

        Version = Math.Max(Version, version);
    }

    public bool ApplyConfirmed(Guid customerId, decimal total, string currency, DateTime occurredAt, long version)
    {
        if (Status is "Confirmed" or "Cancelled")
            return false;

        FillHeader(customerId, total, currency);
        Status = "Confirmed";
        ConfirmedAt = occurredAt;
        Version = Math.Max(Version, version);
        return true;
    }

    public bool ApplyCancelled(Guid customerId, string reason, DateTime occurredAt, long version)
    {
        if (Status is "Confirmed" or "Cancelled")
            return false;

        if (CustomerId == Guid.Empty)
            CustomerId = customerId;
        Status = "Cancelled";
        CancelReason = string.IsNullOrWhiteSpace(reason) ? "Cancelled." : reason.Trim();
        CancelledAt = occurredAt;
        Version = Math.Max(Version, version);
        return true;
    }

    private void FillHeader(Guid customerId, decimal total, string currency)
    {
        if (CustomerId == Guid.Empty)
            CustomerId = customerId;
        if (Total == 0)
            Total = total;
        if (string.IsNullOrEmpty(Currency) && !string.IsNullOrWhiteSpace(currency))
            Currency = currency.Trim().ToUpperInvariant();
    }
}

public static class SalesSummary
{
    public static IReadOnlyList<SalesCurrencyTotal> Summarize(IEnumerable<Sale> sales, DateTime fromUtc, DateTime toUtc)
    {
        return sales
            .Where(sale => sale.Status == "Confirmed" && sale.ConfirmedAt is not null && sale.ConfirmedAt >= fromUtc && sale.ConfirmedAt < toUtc)
            .GroupBy(sale => sale.Currency)
            .Select(group => new SalesCurrencyTotal(
                group.Key,
                group.Count(),
                group.Sum(sale => sale.Total),
                group.Sum(sale => sale.Lines.Sum(line => line.Quantity))))
            .OrderBy(total => total.Currency)
            .ToArray();
    }
}

public sealed record SalesCurrencyTotal(string Currency, int OrderCount, decimal Revenue, int Units);
