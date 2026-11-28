namespace EventBus.Messages.Events;

public sealed record ProductVariantContract(
    Guid VariantId,
    string Sku,
    decimal Amount,
    string Currency,
    int Quantity,
    int ReservedQuantity,
    bool IsActive);
