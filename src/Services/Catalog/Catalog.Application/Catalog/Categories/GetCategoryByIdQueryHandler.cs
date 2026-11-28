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

public sealed class GetCategoryByIdQueryHandler : IRequestHandler<GetCategoryByIdQuery, CategoryDto?>
{
    private readonly ICategoryRepository _categories;
    private readonly ICacheService _cache;

    public GetCategoryByIdQueryHandler(ICategoryRepository categories, ICacheService cache)
    {
        _categories = categories;
        _cache = cache;
    }

    public async Task<CategoryDto?> Handle(GetCategoryByIdQuery query, CancellationToken cancellationToken)
    {
        var version = await _cache.GetNumberAsync(CacheKeys.CategoryVersion, cancellationToken);
        var key = $"{CacheKeys.CategoryPrefix}{version}:{query.Id:N}";
        return await _cache.GetOrCreateAsync(key, CacheKeys.CategoryTtl, async ct =>
        {
            var category = await _categories.GetByIdAsync(query.Id, ct);
            return category is null ? null : CategoryRules.ToDto(category);
        }, cancellationToken);
    }
}
