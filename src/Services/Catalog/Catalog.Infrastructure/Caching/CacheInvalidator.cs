using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Catalog.Application.Constants;

namespace Catalog.Infrastructure.Caching;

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
