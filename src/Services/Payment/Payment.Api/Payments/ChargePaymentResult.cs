using FluentValidation;
using MediatR;

namespace Payment.Api.Payments;

public sealed record ChargePaymentResult(bool Created, PaymentReceipt Receipt);
