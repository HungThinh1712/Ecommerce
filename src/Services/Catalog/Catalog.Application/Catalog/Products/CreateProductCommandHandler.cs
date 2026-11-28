using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IAttributeDefinitionRepository _attributes;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public CreateProductCommandHandler(
        IProductRepository products,
        ICategoryRepository categories,
        IAttributeDefinitionRepository attributes,
        IClock clock,
        CacheInvalidationBuffer cache)
    {
        _products = products;
        _categories = categories;
        _attributes = attributes;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        await CatalogRules.RequireCategoryAsync(_categories, command.CategoryId, cancellationToken);
        var slug = await CatalogRules.AllocateSlugAsync(_products, command.Slug, command.Name, null, cancellationToken);
        await CatalogRules.EnsureSkusAvailableAsync(_products, command.Variants.Select(variant => variant.Sku), cancellationToken);
        var definitions = await _attributes.ListByCategoryAsync(command.CategoryId, cancellationToken);
        var now = _clock.UtcNow;
        var product = Product.Create(command.Name, slug, command.Description, command.MetadataJson, command.CategoryId, now);

        foreach (var variant in command.Variants)
            product.AddVariant(new Sku(variant.Sku), variant.Name, new Money(variant.Price, variant.Currency), variant.Quantity, now, announce: false);

        foreach (var image in command.Images)
            product.AddImage(image.Url, image.AltText, image.SortOrder, image.IsPrimary, now, announce: false);

        if (command.Attributes.Count > 0 || definitions.Any(definition => definition.IsRequired))
        {
            var (values, required) = CatalogRules.BindAttributes(definitions, command.Attributes);
            product.ReplaceAttributes(values, required, now, announce: false);
        }

        product.CompleteCreation();
        await _products.AddAsync(product, cancellationToken);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}
