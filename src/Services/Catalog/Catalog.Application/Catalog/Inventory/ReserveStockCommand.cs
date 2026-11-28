using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Inventory;

public sealed record ReserveStockCommand(Guid ReservationId, Guid VariantId, int Quantity) : ICommand<ReservationResult>;
