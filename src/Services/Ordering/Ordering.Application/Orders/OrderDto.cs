using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public sealed record OrderDto(Guid Id, Guid CustomerId, string Status, string Currency, decimal Total, string? FailureReason, DateTime CreatedAt, IReadOnlyList<OrderLineDto> Lines);
