using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public interface IInventoryStore
{
    Task<VariantOffer?> GetOfferAsync(Guid variantId, CancellationToken cancellationToken);
    Task<InventorySnapshot?> GetSnapshotAsync(Guid variantId, CancellationToken cancellationToken);
    Task<bool> TryReserveAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken);
    Task<bool> TryReleaseAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken);
    Task<bool> TryCommitAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken);
}
