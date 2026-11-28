using FluentValidation;
using MediatR;

namespace Payment.Api.Payments;

public sealed class ChargePaymentCommandHandler : IRequestHandler<ChargePaymentCommand, ChargePaymentResult>
{
    private readonly PaymentStore _payments;

    public ChargePaymentCommandHandler(PaymentStore payments) => _payments = payments;

    public Task<ChargePaymentResult> Handle(ChargePaymentCommand command, CancellationToken cancellationToken)
    {
        var created = false;
        var currency = command.Currency.Trim().ToUpperInvariant();
        var receipt = _payments.Save(command.OrderId, command.Amount, currency, () => created = true);
        return Task.FromResult(new ChargePaymentResult(created, receipt));
    }
}
