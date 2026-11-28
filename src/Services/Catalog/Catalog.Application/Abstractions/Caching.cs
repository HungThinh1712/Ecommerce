namespace Catalog.Application.Abstractions;

public interface ICacheService
{
    Task<T?> GetOrCreateAsync<T>(string key, TimeSpan ttl, Func<CancellationToken, Task<T?>> factory, CancellationToken cancellationToken) where T : class;
    Task RemoveAsync(string key, CancellationToken cancellationToken);
    Task<long> IncrementAsync(string key, CancellationToken cancellationToken);
    Task<long> GetNumberAsync(string key, CancellationToken cancellationToken);
}

public interface ICacheInvalidator
{
    Task FlushAsync(CacheInvalidationBuffer buffer, CancellationToken cancellationToken);
}

public sealed class CacheInvalidationBuffer
{
    public bool ProductsChanged { get; private set; }
    public bool CategoriesChanged { get; private set; }
    public HashSet<Guid> ProductIds { get; } = [];

    public void ProductChanged(Guid productId)
    {
        ProductsChanged = true;
        ProductIds.Add(productId);
    }

    public void MarkCategoriesChanged() => CategoriesChanged = true;
}

public static class CacheKeys
{
    public const string ProductPrefix = "catalog:product:";
    public const string ListingVersion = "catalog:listings:version";
    public const string CategoryVersion = "catalog:categories:version";
    public const string CategoryPrefix = "catalog:category:";
    public const string CategoryListPrefix = "catalog:categories:";
    public static readonly TimeSpan ProductTtl = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan CategoryTtl = TimeSpan.FromMinutes(10);
}
