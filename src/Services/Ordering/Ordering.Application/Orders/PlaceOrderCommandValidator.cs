using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(command => command.CustomerId).NotEmpty();
        RuleFor(command => command.Lines).NotEmpty().Must(lines => lines.Count <= 20);
        RuleForEach(command => command.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.VariantId).NotEmpty();
            line.RuleFor(item => item.Quantity).InclusiveBetween(1, 100);
        });
        RuleFor(command => command.Lines).Must(lines => lines.Select(line => line.VariantId).Distinct().Count() == lines.Count)
            .WithMessage("Each variant can appear only once on an order.");
    }
}
