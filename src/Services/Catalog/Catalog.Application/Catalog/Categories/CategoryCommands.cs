using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Categories;

public sealed record CreateCategoryCommand(string Name, string? Slug, string? Description, Guid? ParentCategoryId) : ICommand<WriteResult>;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(Category.MaxNameLength);
        RuleFor(command => command.Description).MaximumLength(Category.MaxDescriptionLength);
    }
}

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

public sealed record UpdateCategoryCommand(Guid Id, long ExpectedVersion, string Name, string? Slug, string? Description, Guid? ParentCategoryId) : ICommand<WriteResult>;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(Category.MaxNameLength);
        RuleFor(command => command.Description).MaximumLength(Category.MaxDescriptionLength);
    }
}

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

public sealed record DeleteCategoryCommand(Guid Id, long ExpectedVersion) : ICommand<WriteResult>;

public sealed class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
    }
}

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
            throw AppException.Conflict("category.children", "Remove child categories before deleting this category.");
        if (await _categories.HasProductsAsync(category.Id, cancellationToken))
            throw AppException.Conflict("category.products", "Reassign products before deleting this category.");

        category.SoftDelete(_clock.UtcNow);
        _cache.MarkCategoriesChanged();
        return new WriteResult(category.Id, category.Version);
    }
}

public sealed record GetCategoryByIdQuery(Guid Id) : IQuery<CategoryDto?>;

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

public sealed record GetCategoriesQuery : IQuery<IReadOnlyList<CategoryDto>>;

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

internal static class CategoryRules
{
    public static async Task EnsureParentAsync(ICategoryRepository categories, Guid? parentId, Guid? selfId, CancellationToken cancellationToken)
    {
        if (parentId is null)
            return;

        if (parentId == selfId)
            throw AppException.Validation("category.parent", "A category cannot be its own parent.");

        var cursor = parentId;
        for (var depth = 0; depth < 20 && cursor is not null; depth++)
        {
            if (cursor == selfId)
                throw AppException.Conflict("category.cycle", "Category parent would create a cycle.");

            var parent = await categories.GetByIdAsync(cursor.Value, cancellationToken) ?? throw AppException.NotFound("Parent category was not found.");
            cursor = parent.ParentCategoryId;
        }
    }

    public static async Task<Slug> AllocateSlugAsync(ICategoryRepository categories, string? requestedSlug, string name, Guid? excludingId, CancellationToken cancellationToken)
    {
        Slug slug;
        try
        {
            slug = string.IsNullOrWhiteSpace(requestedSlug) ? Slug.FromName(name) : new Slug(requestedSlug);
        }
        catch (DomainException ex)
        {
            throw new AppException(422, ex.Code, ex.Message);
        }

        if (!await categories.SlugExistsAsync(slug.Value, excludingId, cancellationToken))
            return slug;

        if (!string.IsNullOrWhiteSpace(requestedSlug))
            throw AppException.Conflict("slug.taken", "Slug is already in use.");

        for (var suffix = 2; suffix <= 50; suffix++)
        {
            var candidate = slug.WithSuffix(suffix.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (!await categories.SlugExistsAsync(candidate.Value, excludingId, cancellationToken))
                return candidate;
        }

        throw AppException.Conflict("slug.taken", "Could not allocate a unique slug.");
    }

    public static CategoryDto ToDto(Category category) =>
        new(category.Id, category.Name, category.Slug.Value, category.Description, category.ParentCategoryId, category.Version);
}
