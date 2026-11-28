using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.Identity;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public interface IProductRepository
{
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? excludingProductId, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken);
}

public interface IProductReadStore
{
    Task<ProductDetailsDto?> GetByIdAsync(Guid id, bool publishedOnly, bool includeStock, CancellationToken cancellationToken);
    Task<PagedResult<ProductListItemDto>> SearchAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken);
}

public interface ICategoryRepository
{
    Task AddAsync(Category category, CancellationToken cancellationToken);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? excludingCategoryId, CancellationToken cancellationToken);
    Task<bool> HasChildrenAsync(Guid categoryId, CancellationToken cancellationToken);
    Task<bool> HasProductsAsync(Guid categoryId, CancellationToken cancellationToken);
}

public interface IAttributeDefinitionRepository
{
    Task AddAsync(ProductAttributeDefinition definition, CancellationToken cancellationToken);
    Task<ProductAttributeDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductAttributeDefinition>> ListByCategoryAsync(Guid categoryId, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(Guid categoryId, string code, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> IsUsedAsync(Guid definitionId, CancellationToken cancellationToken);
    void Remove(ProductAttributeDefinition definition);
}

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);
}

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken);
    Task<RefreshToken?> LockByHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task<IReadOnlyList<RefreshToken>> LockFamilyAsync(Guid familyId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RefreshToken>> LockActiveByUserAsync(Guid userId, CancellationToken cancellationToken);
}

public interface IStockReservationRepository
{
    Task AddAsync(StockReservation reservation, CancellationToken cancellationToken);
    Task<StockReservation?> LockAsync(Guid reservationId, CancellationToken cancellationToken);
}

public interface IInventoryStore
{
    Task<VariantOffer?> GetOfferAsync(Guid variantId, CancellationToken cancellationToken);
    Task<InventorySnapshot?> GetSnapshotAsync(Guid variantId, CancellationToken cancellationToken);
    Task<bool> TryReserveAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken);
    Task<bool> TryReleaseAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken);
    Task<bool> TryCommitAsync(Guid variantId, int quantity, DateTime utcNow, CancellationToken cancellationToken);
}

public interface IOutboxWriter
{
    void Enqueue<TEvent>(TEvent integrationEvent) where TEvent : IntegrationEvent;
}

public interface ITransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken);
}

public interface IClock
{
    DateTime UtcNow { get; }
}

public sealed record ProductSearchCriteria(
    int Page,
    int PageSize,
    string? Search,
    Guid? CategoryId,
    ProductStatus? Status,
    bool PublishedOnly,
    bool IncludeStock);

public sealed record VariantOffer(
    Guid VariantId,
    Guid ProductId,
    string Sku,
    decimal UnitPrice,
    string Currency,
    bool VariantActive,
    string ProductStatus,
    bool ProductDeleted);

public sealed record InventorySnapshot(
    Guid VariantId,
    string Sku,
    int Quantity,
    int ReservedQuantity,
    long Version);
