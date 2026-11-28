using MongoDB.Driver;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Persistence;

public sealed class MongoCatalogProjection : ICatalogProjection
{
    private readonly IMongoCollection<ProductProjectionDocument> _products;

    public MongoCatalogProjection(IMongoDatabase database) => _products = database.GetCollection<ProductProjectionDocument>("catalogProducts");

    public async Task ApplyProductAsync(Guid productId, string name, string status, long version, IReadOnlyList<ProjectedVariant> variants, CancellationToken cancellationToken)
    {
        var existing = await _products.Find(product => product.Id == productId).FirstOrDefaultAsync(cancellationToken);
        if (existing is not null && existing.Version > version)
            return;

        var document = existing ?? new ProductProjectionDocument { Id = productId };
        document.Name = name;
        document.Status = status;
        document.Version = Math.Max(document.Version, version);
        if (variants.Count > 0)
        {
            document.Variants = variants.Select(variant => new VariantProjectionDocument
            {
                VariantId = variant.VariantId,
                Sku = variant.Sku,
                Amount = variant.Amount,
                Currency = variant.Currency,
                IsActive = variant.IsActive,
                Quantity = variant.Quantity,
                ReservedQuantity = variant.ReservedQuantity,
                InventoryVersion = 0
            }).ToList();
        }

        await _products.ReplaceOneAsync(product => product.Id == productId, document, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }

    public async Task ApplyPriceAsync(Guid productId, Guid variantId, decimal amount, string currency, long version, CancellationToken cancellationToken)
    {
        var product = await _products.Find(item => item.Id == productId).FirstOrDefaultAsync(cancellationToken);
        if (product is null || product.Version > version)
            return;

        var variant = product.Variants.FirstOrDefault(item => item.VariantId == variantId);
        if (variant is null)
            return;

        variant.Amount = amount;
        variant.Currency = currency;
        product.Version = version;
        await _products.ReplaceOneAsync(item => item.Id == productId, product, cancellationToken: cancellationToken);
    }

    public async Task ApplyInventoryAsync(Guid variantId, int quantity, int reservedQuantity, long version, CancellationToken cancellationToken)
    {
        var product = await _products.Find(item => item.Variants.Any(variant => variant.VariantId == variantId)).FirstOrDefaultAsync(cancellationToken);
        if (product is null)
            return;

        var variant = product.Variants.First(item => item.VariantId == variantId);
        if (variant.InventoryVersion > version)
            return;

        variant.Quantity = quantity;
        variant.ReservedQuantity = reservedQuantity;
        variant.InventoryVersion = version;
        await _products.ReplaceOneAsync(item => item.Id == product.Id, product, cancellationToken: cancellationToken);
    }

    public async Task MarkDeletedAsync(Guid productId, long version, CancellationToken cancellationToken)
    {
        var product = await _products.Find(item => item.Id == productId).FirstOrDefaultAsync(cancellationToken);
        if (product is null || product.Version > version)
            return;

        product.Status = "Deleted";
        product.Version = version;
        await _products.ReplaceOneAsync(item => item.Id == productId, product, cancellationToken: cancellationToken);
    }

    public async Task<KnownVariant?> FindVariantAsync(Guid variantId, CancellationToken cancellationToken)
    {
        var product = await _products.Find(item => item.Variants.Any(variant => variant.VariantId == variantId)).FirstOrDefaultAsync(cancellationToken);
        var variant = product?.Variants.FirstOrDefault(item => item.VariantId == variantId);
        return product is null || variant is null
            ? null
            : new KnownVariant(product.Id, product.Name, product.Status, variant.VariantId, variant.Sku, variant.IsActive);
    }
}
