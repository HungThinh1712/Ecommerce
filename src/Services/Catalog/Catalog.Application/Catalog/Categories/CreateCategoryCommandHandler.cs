using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Categories;

public sealed class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, WriteResult>
{
    private readonly ICategoryRepository _categories;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public CreateCategoryCommandHandler(ICategoryRepository categories, IClock clock, CacheInvalidationBuffer cache)
    {
        _categories = categories;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(CreateCategoryCommand command, CancellationToken cancellationToken)
    {
        await CategoryRules.EnsureParentAsync(_categories, command.ParentCategoryId, null, cancellationToken);
        var slug = await CategoryRules.AllocateSlugAsync(_categories, command.Slug, command.Name, null, cancellationToken);
        var category = Category.Create(command.Name, slug, command.Description, command.ParentCategoryId, _clock.UtcNow);
        await _categories.AddAsync(category, cancellationToken);
        _cache.MarkCategoriesChanged();
        return new WriteResult(category.Id, category.Version);
    }
}
