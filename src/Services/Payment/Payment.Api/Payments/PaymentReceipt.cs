using System.Collections.Concurrent;

namespace Payment.Api.Payments;

public sealed record PaymentReceipt(Guid PaymentId, Guid OrderId, decimal Amount, string Currency, string Status);
