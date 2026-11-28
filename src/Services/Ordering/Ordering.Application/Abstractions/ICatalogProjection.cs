using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface ICatalogProjection
{
    Task ApplyProductAsync(Guid productId, string name, string status, long version, IReadOnlyList<ProjectedVariant> variants, CancellationToken cancellationToken);
    Task ApplyPriceAsync(Guid productId, Guid variantId, decimal amount, string currency, long version, CancellationToken cancellationToken);
    Task ApplyInventoryAsync(Guid variantId, int quantity, int reservedQuantity, long version, CancellationToken cancellationToken);
    Task MarkDeletedAsync(Guid productId, long version, CancellationToken cancellationToken);
    Task<KnownVariant?> FindVariantAsync(Guid variantId, CancellationToken cancellationToken);
}
