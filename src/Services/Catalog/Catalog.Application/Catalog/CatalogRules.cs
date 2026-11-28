using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using Catalog.Domain.Constants;

namespace Catalog.Application.Catalog;

internal static class CatalogRules
{
    public static async Task<Slug> AllocateSlugAsync(
        IProductRepository products,
        string? requestedSlug,
        string name,
        Guid? excludingProductId,
        CancellationToken cancellationToken)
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

        if (!await products.SlugExistsAsync(slug.Value, excludingProductId, cancellationToken))
            return slug;

        if (!string.IsNullOrWhiteSpace(requestedSlug))
            throw AppException.Conflict(CatalogErrors.SlugTaken, "Slug is already in use.");

        for (var suffix = 2; suffix <= 50; suffix++)
        {
            var candidate = slug.WithSuffix(suffix.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (!await products.SlugExistsAsync(candidate.Value, excludingProductId, cancellationToken))
                return candidate;
        }

        throw AppException.Conflict(CatalogErrors.SlugTaken, "Could not allocate a unique slug.");
    }

    public static async Task<Category> RequireCategoryAsync(ICategoryRepository categories, Guid categoryId, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(categoryId, cancellationToken);
        if (category is null)
            throw AppException.NotFound("Category was not found.");

        return category;
    }

    public static async Task EnsureSkusAvailableAsync(IProductRepository products, IEnumerable<string> skus, CancellationToken cancellationToken)
    {
        foreach (var raw in skus)
        {
            var sku = new Sku(raw);
            if (await products.SkuExistsAsync(sku.Value, cancellationToken))
                throw AppException.Conflict(CatalogErrors.SkuTaken, $"SKU '{sku.Value}' is already in use.");
        }
    }

    public static (List<(Guid DefinitionId, Domain.Enums.AttributeDataType DataType, string Value, string? Metadata)> Values, HashSet<Guid> Required) BindAttributes(
        IReadOnlyCollection<ProductAttributeDefinition> definitions,
        IReadOnlyCollection<AttributeInput>? inputs)
    {
        var byId = definitions.ToDictionary(definition => definition.Id);
        var values = new List<(Guid, Domain.Enums.AttributeDataType, string, string?)>();
        foreach (var input in inputs ?? [])
        {
            if (!byId.TryGetValue(input.DefinitionId, out var definition))
                throw AppException.Validation(CatalogErrors.AttributeUnknown, "An attribute does not belong to the product category.");

            values.Add((definition.Id, definition.DataType, input.Value, input.Metadata));
        }

        var required = definitions.Where(definition => definition.IsRequired).Select(definition => definition.Id).ToHashSet();
        return (values, required);
    }
}
