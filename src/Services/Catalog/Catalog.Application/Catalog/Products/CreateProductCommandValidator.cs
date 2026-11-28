using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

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
