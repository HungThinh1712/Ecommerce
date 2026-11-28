using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(Product.MaxNameLength);
        RuleFor(command => command.Description).MaximumLength(Product.MaxDescriptionLength);
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleForEach(command => command.Attributes).SetValidator(new AttributeInputValidator());
    }
}
