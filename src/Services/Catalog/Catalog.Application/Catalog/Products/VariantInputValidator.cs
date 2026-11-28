using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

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
