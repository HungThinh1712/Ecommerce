using FluentValidation;
using MediatR;

namespace Payment.Api.Payments;

public sealed class ChargePaymentCommandValidator : AbstractValidator<ChargePaymentCommand>
{
    public ChargePaymentCommandValidator()
    {
        RuleFor(command => command.OrderId).NotEmpty().WithMessage("A payment needs an order.");
        RuleFor(command => command.Amount).GreaterThan(0).WithMessage("Amount must be greater than zero.");
        RuleFor(command => command.Currency)
            .Must(currency => currency is not null && currency.Trim().Length == 3 && currency.Trim().All(char.IsLetter))
            .WithMessage("Currency must be a 3-letter ISO code.");
    }
}
