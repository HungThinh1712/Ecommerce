using Ordering.Domain.Constants;

namespace Ordering.Domain.Orders;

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
            throw new OrderRuleException(OrderingErrors.Variant, "A variant is required.");
        if (quantity <= 0)
            throw new OrderRuleException(OrderingErrors.Quantity, "Quantity must be greater than zero.");
        if (reservationId == Guid.Empty)
            throw new OrderRuleException(OrderingErrors.Reservation, "A reservation id is required.");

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
            throw new OrderRuleException(OrderingErrors.Snapshot, "The line price was already captured.");
        if (string.IsNullOrWhiteSpace(sku))
            throw new OrderRuleException(OrderingErrors.Sku, "SKU is required on the price snapshot.");
        if (unitPrice <= 0)
            throw new OrderRuleException(OrderingErrors.Price, "Checkout price must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new OrderRuleException(OrderingErrors.Currency, "Currency must be a 3-letter ISO code.");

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
