using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed class CreateAttributeCommandValidator : AbstractValidator<CreateAttributeCommand>
{
    public CreateAttributeCommandValidator()
    {
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(ProductAttributeDefinition.MaxNameLength);
        RuleFor(command => command.Code).NotEmpty().MaximumLength(ProductAttributeDefinition.MaxCodeLength);
        RuleFor(command => command.DataType).IsInEnum();
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}
