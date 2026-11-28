using FluentValidation;
using MediatR;

namespace Payment.Api.Payments;

public sealed record ChargePaymentCommand(Guid OrderId, decimal Amount, string Currency) : IRequest<ChargePaymentResult>;
