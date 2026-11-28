using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public sealed class OrderNotFoundException : Exception
{
    public OrderNotFoundException() : base("Order was not found.")
    {
    }
}
