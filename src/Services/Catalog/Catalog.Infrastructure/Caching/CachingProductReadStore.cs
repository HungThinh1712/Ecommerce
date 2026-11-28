using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Catalog.Application.Constants;

namespace Catalog.Infrastructure.Caching;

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
