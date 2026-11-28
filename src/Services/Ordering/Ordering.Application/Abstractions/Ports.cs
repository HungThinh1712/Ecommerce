using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface IOrderRepository
{
    Task InsertAsync(Order order, CancellationToken cancellationToken);
    Task UpdateAsync(Order order, IntegrationEvent? unpublishedEvent, CancellationToken cancellationToken);
    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<UnpublishedEvent>> ListUnpublishedAsync(CancellationToken cancellationToken);
    Task ClearUnpublishedAsync(Guid orderId, Guid eventId, CancellationToken cancellationToken);
}

public interface ICatalogCheckout
{
    Task<ReservedLine> ReserveAsync(Guid reservationId, Guid variantId, int quantity, CancellationToken cancellationToken);
    Task ReleaseAsync(Guid reservationId, CancellationToken cancellationToken);
    Task CommitAsync(Guid reservationId, CancellationToken cancellationToken);
}

public interface IPaymentClient
{
    Task<AcceptedPayment> ChargeAsync(Guid orderId, decimal amount, string currency, CancellationToken cancellationToken);
}

public sealed record AcceptedPayment(Guid PaymentId, string Status);

public interface ICatalogProjection
{
    Task ApplyProductAsync(Guid productId, string name, string status, long version, IReadOnlyList<ProjectedVariant> variants, CancellationToken cancellationToken);
    Task ApplyPriceAsync(Guid productId, Guid variantId, decimal amount, string currency, long version, CancellationToken cancellationToken);
    Task ApplyInventoryAsync(Guid variantId, int quantity, int reservedQuantity, long version, CancellationToken cancellationToken);
    Task MarkDeletedAsync(Guid productId, long version, CancellationToken cancellationToken);
    Task<KnownVariant?> FindVariantAsync(Guid variantId, CancellationToken cancellationToken);
}

public interface IInbox
{
    Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken);
    Task<bool> TryRecordAsync(Guid eventId, CancellationToken cancellationToken);
}

public interface IOrderEventPublisher
{
    Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken);
}

public sealed record ReservedLine(Guid ReservationId, Guid VariantId, string Sku, decimal UnitPrice, string Currency, int Quantity);

public sealed record ProjectedVariant(Guid VariantId, string Sku, decimal Amount, string Currency, bool IsActive, int Quantity, int ReservedQuantity);

public sealed record KnownVariant(Guid ProductId, string ProductName, string Status, Guid VariantId, string Sku, bool IsActive);

public sealed record UnpublishedEvent(Guid OrderId, IntegrationEvent Event);

public sealed class CatalogRejectedException : Exception
{
    public int StatusCode { get; }

    public CatalogRejectedException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}
