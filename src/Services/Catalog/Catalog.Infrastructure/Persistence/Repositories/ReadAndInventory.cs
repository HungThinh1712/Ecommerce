using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class ProductReadStore : IProductReadStore
{
    private readonly CatalogDbContext _db;

    public ProductReadStore(CatalogDbContext db) => _db = db;

    public async Task<ProductDetailsDto?> GetByIdAsync(Guid id, bool publishedOnly, bool includeStock, CancellationToken cancellationToken)
    {
        var product = await Query().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null || (publishedOnly && product.Status != ProductStatus.Active))
            return null;

        return Map(product, includeStock);
    }

    public async Task<PagedResult<ProductListItemDto>> SearchAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var query = _db.Products.AsNoTracking().AsQueryable();
        if (criteria.PublishedOnly)
            query = query.Where(product => product.Status == ProductStatus.Active);
        else if (criteria.Status is not null)
            query = query.Where(product => product.Status == criteria.Status.Value);

        if (criteria.CategoryId is not null)
            query = query.Where(product => product.CategoryId == criteria.CategoryId);

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var search = criteria.Search.Trim();
            query = query.Where(product => product.Name.Contains(search));
        }

        var total = await query.CountAsync(cancellationToken);
        var ids = await query.OrderBy(product => product.Name)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(product => product.Id)
            .ToListAsync(cancellationToken);

        var products = await Query().Where(product => ids.Contains(product.Id)).ToListAsync(cancellationToken);
        var order = ids.Select((id, index) => (id, index)).ToDictionary(item => item.id, item => item.index);
        var items = products
            .OrderBy(product => order[product.Id])
            .Select(product => MapListItem(product, criteria.IncludeStock))
            .ToArray();

        return new PagedResult<ProductListItemDto>(items, criteria.Page, criteria.PageSize, total);
    }

    private IQueryable<Product> Query() =>
        _db.Products.AsNoTracking()
            .Include(product => product.Variants).ThenInclude(variant => variant.Inventory)
            .Include(product => product.Images)
            .Include(product => product.AttributeValues);

    private static ProductDetailsDto Map(Product product, bool includeStock) =>
        new(
            product.Id,
            product.Name,
            product.Slug.Value,
            product.Description,
            product.MetadataJson,
            product.CategoryId,
            product.Status.ToString(),
            product.Version,
            product.CreatedAt,
            product.UpdatedAt,
            product.Variants.Select(variant => new VariantDto(
                variant.Id,
                variant.Sku.Value,
                variant.Name,
                variant.Price.Amount,
                variant.Price.Currency,
                variant.IsActive,
                variant.Inventory.Available > 0,
                includeStock ? variant.Inventory.Available : null)).ToArray(),
            product.Images.OrderBy(image => image.SortOrder).Select(image => new ImageDto(image.Id, image.Url, image.AltText, image.SortOrder, image.IsPrimary)).ToArray(),
            product.AttributeValues.Select(value => new AttributeValueDto(value.DefinitionId, value.Value, value.JsonMetadata)).ToArray());

    private static ProductListItemDto MapListItem(Product product, bool includeStock)
    {
        var priced = product.Variants.Where(variant => variant.IsActive).OrderBy(variant => variant.Price.Amount).FirstOrDefault();
        return new ProductListItemDto(
            product.Id,
            product.Name,
            product.Slug.Value,
            product.Status.ToString(),
            product.CategoryId,
            priced?.Price.Amount,
            priced?.Price.Currency,
            product.Images.OrderByDescending(image => image.IsPrimary).ThenBy(image => image.SortOrder).FirstOrDefault()?.Url,
            product.Variants.Any(variant => variant.IsActive && variant.Inventory.Available > 0),
            product.Version);
    }
}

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
