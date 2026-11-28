using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record CreateProductCommand(
    string Name,
    string? Slug,
    string? Description,
    string? MetadataJson,
    Guid CategoryId,
    IReadOnlyList<VariantInput> Variants,
    IReadOnlyList<ImageInput> Images,
    IReadOnlyList<AttributeInput> Attributes) : ICommand<WriteResult>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(Product.MaxNameLength);
        RuleFor(command => command.Description).MaximumLength(Product.MaxDescriptionLength);
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.Variants).NotNull();
        RuleFor(command => command.Images).NotNull();
        RuleFor(command => command.Attributes).NotNull();
        RuleForEach(command => command.Variants).SetValidator(new VariantInputValidator());
        RuleForEach(command => command.Images).SetValidator(new ImageInputValidator());
        RuleForEach(command => command.Attributes).SetValidator(new AttributeInputValidator());
    }
}

public sealed class VariantInputValidator : AbstractValidator<VariantInput>
{
    public VariantInputValidator()
    {
        RuleFor(variant => variant.Sku).NotEmpty().MaximumLength(Sku.MaxLength)
            .Must(sku =>
            {
                try { _ = new Sku(sku); return true; }
                catch { return false; }
            }).WithMessage("SKU must be 2-64 characters and contain only letters, digits, hyphens, or underscores.");
        RuleFor(variant => variant.Name).NotEmpty().MaximumLength(200);
        RuleFor(variant => variant.Price).GreaterThan(0);
        RuleFor(variant => variant.Currency).NotEmpty().Length(3);
        RuleFor(variant => variant.Quantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class ImageInputValidator : AbstractValidator<ImageInput>
{
    public ImageInputValidator()
    {
        RuleFor(image => image.Url).NotEmpty().MaximumLength(2048);
        RuleFor(image => image.AltText).MaximumLength(300);
        RuleFor(image => image.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class AttributeInputValidator : AbstractValidator<AttributeInput>
{
    public AttributeInputValidator()
    {
        RuleFor(attribute => attribute.DefinitionId).NotEmpty();
        RuleFor(attribute => attribute.Value).NotEmpty().MaximumLength(500);
        RuleFor(attribute => attribute.Metadata).MaximumLength(4000);
    }
}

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
