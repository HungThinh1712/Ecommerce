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
