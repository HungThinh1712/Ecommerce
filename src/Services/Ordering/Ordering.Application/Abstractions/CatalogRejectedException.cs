using EventBus.Messages.Events;
using Ordering.Domain.Orders;

namespace Ordering.Application.Abstractions;

public sealed class CatalogRejectedException : Exception
{
    public int StatusCode { get; }

    public CatalogRejectedException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}
