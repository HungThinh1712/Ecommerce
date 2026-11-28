using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Inventory;

public sealed class CommitStockCommandValidator : AbstractValidator<CommitStockCommand>
{
    public CommitStockCommandValidator() => RuleFor(command => command.ReservationId).NotEmpty();
}
