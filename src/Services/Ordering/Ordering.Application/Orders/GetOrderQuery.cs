using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public sealed record GetOrderQuery(Guid Id) : IQuery<OrderDto?>;
