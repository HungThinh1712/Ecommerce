using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

internal sealed class VariantCommandRules : AbstractValidator<AddProductVariantCommand>
{
    public VariantCommandRules()
    {
        RuleFor(command => command.Sku).NotEmpty().MaximumLength(Sku.MaxLength);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Price).GreaterThan(0);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Quantity).GreaterThanOrEqualTo(0);
    }
}
