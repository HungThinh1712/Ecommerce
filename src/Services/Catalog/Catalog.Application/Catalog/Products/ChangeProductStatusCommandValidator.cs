using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class ChangeProductStatusCommandValidator : AbstractValidator<ChangeProductStatusCommand>
{
    public ChangeProductStatusCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
        RuleFor(command => command.Status).IsInEnum();
    }
}
