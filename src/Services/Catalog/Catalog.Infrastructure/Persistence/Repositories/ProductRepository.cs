using System.Data;
using Catalog.Application.Abstractions;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly CatalogDbContext _db;

    public ProductRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(Product product, CancellationToken cancellationToken) =>
        _db.Products.AddAsync(product, cancellationToken).AsTask();

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Products
            .Include(product => product.Variants).ThenInclude(variant => variant.Inventory)
            .Include(product => product.Images)
            .Include(product => product.AttributeValues)
            .FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludingProductId, CancellationToken cancellationToken) =>
        _db.Products.AnyAsync(product => product.Slug == new Slug(slug) && product.Id != excludingProductId, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken) =>
        _db.ProductVariants.AnyAsync(variant => variant.Sku == new Sku(sku), cancellationToken);
}
