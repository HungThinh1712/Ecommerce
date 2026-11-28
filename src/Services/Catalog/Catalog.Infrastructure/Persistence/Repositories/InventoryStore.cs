using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class InventoryStore : IInventoryStore
{
    private readonly CatalogDbContext _db;

    public InventoryStore(CatalogDbContext db) => _db = db;

    public Task<VariantOffer?> GetOfferAsync(Guid variantId, CancellationToken cancellationToken) =>
        (from variant in _db.ProductVariants.AsNoTracking()
         join product in _db.Products.IgnoreQueryFilters().AsNoTracking() on variant.ProductId equals product.Id
         where variant.Id == variantId
         select new VariantOffer(
             variant.Id,
             product.Id,
             variant.Sku.Value,
             variant.Price.Amount,
             variant.Price.Currency,
             variant.IsActive,
             product.Status.ToString(),
             product.IsDeleted))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<InventorySnapshot?> GetSnapshotAsync(Guid variantId, CancellationToken cancellationToken) =>
        (from variant in _db.ProductVariants.AsNoTracking()
         join inventory in _db.Inventories.AsNoTracking() on variant.Id equals inventory.VariantId
         where variant.Id == variantId
         select new InventorySnapshot(variant.Id, variant.Sku.Value, inventory.Quantity, inventory.ReservedQuantity, inventory.Version))
        .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> TryReserveAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken)
    {
        var affected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE Inventories
            SET ReservedQuantity = ReservedQuantity + {quantity},
                Version = Version + 1,
                UpdatedAt = {utcNow}
            WHERE VariantId = {variantId}
              AND Quantity - ReservedQuantity >= {quantity}", cancellationToken);
        return affected == 1;
    }

    public async Task<bool> TryReleaseAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken)
    {
        var affected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE Inventories
            SET ReservedQuantity = ReservedQuantity - {quantity},
                Version = Version + 1,
                UpdatedAt = {utcNow}
            WHERE VariantId = {variantId}
              AND ReservedQuantity >= {quantity}", cancellationToken);
        return affected == 1;
    }

    public async Task<bool> TryCommitAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken)
    {
        var affected = await _db.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE Inventories
            SET Quantity = Quantity - {quantity},
                ReservedQuantity = ReservedQuantity - {quantity},
                Version = Version + 1,
                UpdatedAt = {utcNow}
            WHERE VariantId = {variantId}
              AND ReservedQuantity >= {quantity}
              AND Quantity >= {quantity}", cancellationToken);
        return affected == 1;
    }
}
