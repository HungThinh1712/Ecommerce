using System.Collections.Concurrent;

namespace Payment.Api.Payments;

public sealed class PaymentStore
{
    private readonly ConcurrentDictionary<Guid, PaymentReceipt> _payments = new();

    public PaymentReceipt Save(Guid orderId, decimal amount, string currency, Action onCreate) =>
        _payments.GetOrAdd(orderId, _ =>
        {
            onCreate();
            return new PaymentReceipt(Guid.CreateVersion7(), orderId, amount, currency, "Succeeded");
        });

    public PaymentReceipt? Find(Guid paymentId) =>
        _payments.Values.FirstOrDefault(payment => payment.PaymentId == paymentId);
}
