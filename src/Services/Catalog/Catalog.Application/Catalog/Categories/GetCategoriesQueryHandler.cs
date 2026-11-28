using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;
using Catalog.Application.Constants;

namespace Catalog.Application.Catalog.Categories;

public sealed class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    private readonly ICategoryRepository _categories;
    private readonly ICacheService _cache;

    public GetCategoriesQueryHandler(ICategoryRepository categories, ICacheService cache)
    {
        _categories = categories;
        _cache = cache;
    }

    public async Task<IReadOnlyList<CategoryDto>> Handle(GetCategoriesQuery query, CancellationToken cancellationToken)
    {
        var version = await _cache.GetNumberAsync(CacheKeys.CategoryVersion, cancellationToken);
        var cached = await _cache.GetOrCreateAsync($"{CacheKeys.CategoryListPrefix}{version}", CacheKeys.CategoryTtl, async ct =>
        {
            var categories = await _categories.ListAsync(ct);
            return (IReadOnlyList<CategoryDto>?)categories.Select(CategoryRules.ToDto).ToArray();
        }, cancellationToken);
        return cached ?? [];
    }
}
