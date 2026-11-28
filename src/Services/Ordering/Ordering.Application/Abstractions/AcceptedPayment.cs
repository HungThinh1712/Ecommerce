using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public sealed record AcceptedPayment(Guid PaymentId, string Status);
