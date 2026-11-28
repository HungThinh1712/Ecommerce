using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Catalog.Infrastructure.Caching;

public sealed class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<T?> GetOrCreateAsync<T>(string key, TimeSpan ttl, Func<CancellationToken, Task<T?>> factory, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var db = _redis.GetDatabase();
            var cached = await db.StringGetAsync(key);
            if (cached.HasValue)
                return JsonSerializer.Deserialize<Envelope<T>>(cached.ToString(), JsonOptions)?.Value;

            var lockKey = key + ":lock";
            var acquired = await db.StringSetAsync(lockKey, "1", TimeSpan.FromSeconds(5), When.NotExists);
            if (!acquired)
            {
                await Task.Delay(50, cancellationToken);
                cached = await db.StringGetAsync(key);
                if (cached.HasValue)
                    return JsonSerializer.Deserialize<Envelope<T>>(cached.ToString(), JsonOptions)?.Value;
            }

            try
            {
                var created = await factory(cancellationToken);
                await db.StringSetAsync(key, JsonSerializer.Serialize(new Envelope<T>(created is not null, created), JsonOptions), ttl);
                return created;
            }
            finally
            {
                await db.KeyDeleteAsync(lockKey);
            }
        }
        catch (Exception ex) when (ex is RedisConnectionException or RedisTimeoutException)
        {
            _logger.LogWarning(ex, "Redis is unavailable. Reading {CacheKey} from the database.", key);
            return await factory(cancellationToken);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(key);
        }
        catch (Exception ex) when (ex is RedisConnectionException or RedisTimeoutException)
        {
            _logger.LogWarning(ex, "Redis is unavailable. Cache key {CacheKey} was not removed.", key);
        }
    }

    public async Task<long> IncrementAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            return await _redis.GetDatabase().StringIncrementAsync(key);
        }
        catch (Exception ex) when (ex is RedisConnectionException or RedisTimeoutException)
        {
            _logger.LogWarning(ex, "Redis is unavailable. Cache generation {CacheKey} was not incremented.", key);
            return 0;
        }
    }

    public async Task<long> GetNumberAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var value = await _redis.GetDatabase().StringGetAsync(key);
            return value.HasValue && long.TryParse(value.ToString(), out var number) ? number : 0;
        }
        catch (Exception ex) when (ex is RedisConnectionException or RedisTimeoutException)
        {
            _logger.LogWarning(ex, "Redis is unavailable. Cache generation {CacheKey} defaulted to 0.", key);
            return 0;
        }
    }

    private sealed record Envelope<T>(bool HasValue, T? Value) where T : class;
}

public sealed class CacheInvalidator : ICacheInvalidator
{
    private readonly ICacheService _cache;
    private readonly ILogger<CacheInvalidator> _logger;

    public CacheInvalidator(ICacheService cache, ILogger<CacheInvalidator> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task FlushAsync(CacheInvalidationBuffer buffer, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var productId in buffer.ProductIds)
            {
                foreach (var visibility in new[] { "pub", "staff" })
                {
                    foreach (var stock in new[] { "stock", "nostock" })
                        await _cache.RemoveAsync($"{CacheKeys.ProductPrefix}{productId:N}:{visibility}:{stock}", cancellationToken);
                }
            }

            if (buffer.ProductsChanged)
                await _cache.IncrementAsync(CacheKeys.ListingVersion, cancellationToken);

            if (buffer.CategoriesChanged)
                await _cache.IncrementAsync(CacheKeys.CategoryVersion, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache invalidation failed after the database commit.");
        }
    }
}

public sealed class CachingProductReadStore : IProductReadStore
{
    private readonly ProductReadStore _inner;
    private readonly ICacheService _cache;

    public CachingProductReadStore(ProductReadStore inner, ICacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public Task<ProductDetailsDto?> GetByIdAsync(Guid id, bool publishedOnly, bool includeStock, CancellationToken cancellationToken)
    {
        var key = $"{CacheKeys.ProductPrefix}{id:N}:{(publishedOnly ? "pub" : "staff")}:{(includeStock ? "stock" : "nostock")}";
        return _cache.GetOrCreateAsync(key, CacheKeys.ProductTtl, ct => _inner.GetByIdAsync(id, publishedOnly, includeStock, ct), cancellationToken);
    }

    public async Task<PagedResult<ProductListItemDto>> SearchAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var version = await _cache.GetNumberAsync(CacheKeys.ListingVersion, cancellationToken);
        var key = $"catalog:listings:{version}:{criteria.Page}:{criteria.PageSize}:{criteria.Search}:{criteria.CategoryId}:{criteria.Status}:{criteria.PublishedOnly}:{criteria.IncludeStock}";
        var cached = await _cache.GetOrCreateAsync(key, CacheKeys.ProductTtl, async ct =>
        {
            var page = await _inner.SearchAsync(criteria, ct);
            return (PagedResult<ProductListItemDto>?)page;
        }, cancellationToken);

        return cached ?? new PagedResult<ProductListItemDto>([], criteria.Page, criteria.PageSize, 0);
    }
}
