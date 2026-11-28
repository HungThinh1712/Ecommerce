using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Ordering.Application.Abstractions;
using Ordering.Domain.Orders;

namespace Ordering.Application.Orders;

public sealed record OrderLineDto(Guid VariantId, Guid ReservationId, string Sku, string ProductName, decimal UnitPrice, string Currency, int Quantity, decimal LineTotal);
