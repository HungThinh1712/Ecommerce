using System.Collections.Concurrent;

namespace Payment.Api.Payments;

public sealed record ChargeRequest(Guid OrderId, decimal Amount, string Currency);

public sealed record PaymentReceipt(Guid PaymentId, Guid OrderId, decimal Amount, string Currency, string Status);

public sealed class PaymentStore
{
    private readonly ConcurrentDictionary<Guid, PaymentReceipt> _payments = new();

    public PaymentReceipt Charge(ChargeRequest request)
    {
        if (request.OrderId == Guid.Empty)
            throw new PaymentRejectedException("A payment needs an order.");
        if (request.Amount <= 0)
            throw new PaymentRejectedException("Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3)
            throw new PaymentRejectedException("Currency must be a 3-letter ISO code.");

        return _payments.GetOrAdd(request.OrderId, _ => new PaymentReceipt(
            Guid.CreateVersion7(),
            request.OrderId,
            request.Amount,
            request.Currency.Trim().ToUpperInvariant(),
            "Succeeded"));
    }

    public PaymentReceipt? Find(Guid paymentId) =>
        _payments.Values.FirstOrDefault(payment => payment.PaymentId == paymentId);
}

public sealed class PaymentRejectedException : Exception
{
    public PaymentRejectedException(string message) : base(message)
    {
    }
}
