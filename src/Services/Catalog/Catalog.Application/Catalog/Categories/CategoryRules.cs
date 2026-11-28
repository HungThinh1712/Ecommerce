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

internal static class CategoryRules
{
    public static async Task EnsureParentAsync(ICategoryRepository categories, Guid? parentId, Guid? selfId, CancellationToken cancellationToken)
    {
        if (parentId is null)
            return;

        if (parentId == selfId)
            throw AppException.Validation(CatalogErrors.CategoryParent, "A category cannot be its own parent.");

        var cursor = parentId;
        for (var depth = 0; depth < 20 && cursor is not null; depth++)
        {
            if (cursor == selfId)
                throw AppException.Conflict(CatalogErrors.CategoryCycle, "Category parent would create a cycle.");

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
            throw AppException.Conflict(CatalogErrors.SlugTaken, "Slug is already in use.");

        for (var suffix = 2; suffix <= 50; suffix++)
        {
            var candidate = slug.WithSuffix(suffix.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (!await categories.SlugExistsAsync(candidate.Value, excludingId, cancellationToken))
                return candidate;
        }

        throw AppException.Conflict(CatalogErrors.SlugTaken, "Could not allocate a unique slug.");
    }

    public static CategoryDto ToDto(Category category) =>
        new(category.Id, category.Name, category.Slug.Value, category.Description, category.ParentCategoryId, category.Version);
}
