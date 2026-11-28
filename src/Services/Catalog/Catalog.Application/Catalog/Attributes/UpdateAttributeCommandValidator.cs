using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed class UpdateAttributeCommandValidator : AbstractValidator<UpdateAttributeCommand>
{
    public UpdateAttributeCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(ProductAttributeDefinition.MaxNameLength);
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}
