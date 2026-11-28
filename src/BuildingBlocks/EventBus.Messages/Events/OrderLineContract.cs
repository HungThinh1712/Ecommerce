namespace EventBus.Messages.Events;

public sealed record OrderLineContract(
    Guid VariantId,
    Guid ReservationId,
    string Sku,
    string ProductName,
    decimal UnitPrice,
    string Currency,
    int Quantity);
