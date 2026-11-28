using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Categories;

public sealed class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, WriteResult>
{
    private readonly ICategoryRepository _categories;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public UpdateCategoryCommandHandler(ICategoryRepository categories, IClock clock, CacheInvalidationBuffer cache)
    {
        _categories = categories;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(UpdateCategoryCommand command, CancellationToken cancellationToken)
    {
        var category = await _categories.GetByIdAsync(command.Id, cancellationToken) ?? throw AppException.NotFound("Category was not found.");
        Versions.EnsureMatch(category.Version, command.ExpectedVersion);
        await CategoryRules.EnsureParentAsync(_categories, command.ParentCategoryId, category.Id, cancellationToken);
        var slug = await CategoryRules.AllocateSlugAsync(_categories, command.Slug, command.Name, category.Id, cancellationToken);
        category.Update(command.Name, slug, command.Description, command.ParentCategoryId, _clock.UtcNow);
        _cache.MarkCategoriesChanged();
        return new WriteResult(category.Id, category.Version);
    }
}
