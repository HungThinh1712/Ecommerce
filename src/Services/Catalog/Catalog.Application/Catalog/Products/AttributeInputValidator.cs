using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class AttributeInputValidator : AbstractValidator<AttributeInput>
{
    public AttributeInputValidator()
    {
        RuleFor(attribute => attribute.DefinitionId).NotEmpty();
        RuleFor(attribute => attribute.Value).NotEmpty().MaximumLength(500);
        RuleFor(attribute => attribute.Metadata).MaximumLength(4000);
    }
}
