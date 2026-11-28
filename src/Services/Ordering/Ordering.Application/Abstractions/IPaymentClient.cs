using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public interface IPaymentClient
{
    Task<AcceptedPayment> ChargeAsync(Guid orderId, decimal amount, string currency, CancellationToken cancellationToken);
}
