using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;
using Catalog.Domain.Constants;

namespace Catalog.Application.Catalog.Categories;

public sealed class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, WriteResult>
{
    private readonly ICategoryRepository _categories;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public DeleteCategoryCommandHandler(ICategoryRepository categories, IClock clock, CacheInvalidationBuffer cache)
    {
        _categories = categories;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(DeleteCategoryCommand command, CancellationToken cancellationToken)
    {
        var category = await _categories.GetByIdAsync(command.Id, cancellationToken) ?? throw AppException.NotFound("Category was not found.");
        Versions.EnsureMatch(category.Version, command.ExpectedVersion);
        if (await _categories.HasChildrenAsync(category.Id, cancellationToken))
            throw AppException.Conflict(CatalogErrors.CategoryChildren, "Remove child categories before deleting this category.");
        if (await _categories.HasProductsAsync(category.Id, cancellationToken))
            throw AppException.Conflict(CatalogErrors.CategoryProducts, "Reassign products before deleting this category.");

        category.SoftDelete(_clock.UtcNow);
        _cache.MarkCategoriesChanged();
        return new WriteResult(category.Id, category.Version);
    }
}
