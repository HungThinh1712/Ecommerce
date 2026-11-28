using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IAttributeDefinitionRepository _attributes;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public UpdateProductCommandHandler(IProductRepository products, ICategoryRepository categories, IAttributeDefinitionRepository attributes, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _categories = categories;
        _attributes = attributes;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(UpdateProductCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.Id, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        await CatalogRules.RequireCategoryAsync(_categories, command.CategoryId, cancellationToken);
        var slug = await CatalogRules.AllocateSlugAsync(_products, command.Slug, command.Name, product.Id, cancellationToken);
        var now = _clock.UtcNow;
        var categoryChanged = product.CategoryId != command.CategoryId;
        product.UpdateDetails(command.Name, slug, command.Description, command.MetadataJson, command.CategoryId, now);

        if (command.Attributes is not null || categoryChanged)
        {
            var definitions = await _attributes.ListByCategoryAsync(command.CategoryId, cancellationToken);
            var (values, required) = CatalogRules.BindAttributes(definitions, command.Attributes ?? []);
            product.ReplaceAttributes(values, required, now);
        }

        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}
