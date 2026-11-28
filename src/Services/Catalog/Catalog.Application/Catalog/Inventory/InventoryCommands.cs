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

public sealed class ReserveStockCommandValidator : AbstractValidator<ReserveStockCommand>
{
    public ReserveStockCommandValidator()
    {
        RuleFor(command => command.ReservationId).NotEmpty();
        RuleFor(command => command.VariantId).NotEmpty();
        RuleFor(command => command.Quantity).GreaterThan(0);
    }
}

public sealed class ReserveStockCommandHandler : IRequestHandler<ReserveStockCommand, ReservationResult>
{
    private readonly IStockReservationRepository _reservations;
    private readonly IInventoryStore _inventory;
    private readonly IOutboxWriter _outbox;
    private readonly IClock _clock;

    public ReserveStockCommandHandler(IStockReservationRepository reservations, IInventoryStore inventory, IOutboxWriter outbox, IClock clock)
    {
        _reservations = reservations;
        _inventory = inventory;
        _outbox = outbox;
        _clock = clock;
    }

    public async Task<ReservationResult> Handle(ReserveStockCommand command, CancellationToken cancellationToken)
    {
        var existing = await _reservations.LockAsync(command.ReservationId, cancellationToken);
        if (existing is not null)
        {
            if (existing.VariantId != command.VariantId || existing.Quantity != command.Quantity)
                throw AppException.Conflict("reservation.conflict", "Reservation id was already used with different details.");

            var current = await _inventory.GetOfferAsync(existing.VariantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
            return ToResult(existing, current);
        }

        var offer = await _inventory.GetOfferAsync(command.VariantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
        if (offer.ProductDeleted || offer.ProductStatus != ProductStatus.Active.ToString() || !offer.VariantActive)
            throw AppException.Conflict("variant.unavailable", "Variant is not available for sale.");

        var now = _clock.UtcNow;
        if (!await _inventory.TryReserveAsync(command.VariantId, command.Quantity, now, cancellationToken))
            throw AppException.Conflict("inventory.insufficient", "Insufficient stock to reserve the requested quantity.");

        var reservation = StockReservation.Create(command.ReservationId, command.VariantId, command.Quantity, now);
        await _reservations.AddAsync(reservation, cancellationToken);
        await EnqueueInventoryAsync(offer.ProductId, command.VariantId, cancellationToken);
        return new ReservationResult(reservation.Id, offer.VariantId, offer.Sku, offer.UnitPrice, offer.Currency, command.Quantity, reservation.Status.ToString());
    }

    private async Task EnqueueInventoryAsync(Guid productId, Guid variantId, CancellationToken cancellationToken)
    {
        var snapshot = await _inventory.GetSnapshotAsync(variantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
        _outbox.Enqueue(new InventoryUpdatedIntegrationEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAt = _clock.UtcNow,
            AggregateId = productId,
            AggregateVersion = snapshot.Version,
            VariantId = snapshot.VariantId,
            Sku = snapshot.Sku,
            Quantity = snapshot.Quantity,
            ReservedQuantity = snapshot.ReservedQuantity
        });
    }

    private static ReservationResult ToResult(StockReservation reservation, VariantOffer offer) =>
        new(reservation.Id, offer.VariantId, offer.Sku, offer.UnitPrice, offer.Currency, reservation.Quantity, reservation.Status.ToString());
}

public sealed record ReleaseStockCommand(Guid ReservationId) : ICommand<ReservationResult>;

public sealed class ReleaseStockCommandHandler : IRequestHandler<ReleaseStockCommand, ReservationResult>
{
    private readonly IStockReservationRepository _reservations;
    private readonly IInventoryStore _inventory;
    private readonly IOutboxWriter _outbox;
    private readonly IClock _clock;

    public ReleaseStockCommandHandler(IStockReservationRepository reservations, IInventoryStore inventory, IOutboxWriter outbox, IClock clock)
    {
        _reservations = reservations;
        _inventory = inventory;
        _outbox = outbox;
        _clock = clock;
    }

    public async Task<ReservationResult> Handle(ReleaseStockCommand command, CancellationToken cancellationToken)
    {
        var reservation = await _reservations.LockAsync(command.ReservationId, cancellationToken) ?? throw AppException.NotFound("Reservation was not found.");
        var offer = await _inventory.GetOfferAsync(reservation.VariantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
        if (reservation.Status == ReservationStatus.Released)
            return new ReservationResult(reservation.Id, offer.VariantId, offer.Sku, offer.UnitPrice, offer.Currency, reservation.Quantity, reservation.Status.ToString());

        if (reservation.Status != ReservationStatus.Active)
            throw AppException.Conflict("reservation.state", "Only an active reservation can be released.");

        var now = _clock.UtcNow;
        if (!await _inventory.TryReleaseAsync(reservation.VariantId, reservation.Quantity, now, cancellationToken))
            throw AppException.Conflict("inventory.release", "Reserved stock could not be released.");

        reservation.Release(now);
        var snapshot = await _inventory.GetSnapshotAsync(reservation.VariantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
        _outbox.Enqueue(new InventoryUpdatedIntegrationEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAt = now,
            AggregateId = offer.ProductId,
            AggregateVersion = snapshot.Version,
            VariantId = snapshot.VariantId,
            Sku = snapshot.Sku,
            Quantity = snapshot.Quantity,
            ReservedQuantity = snapshot.ReservedQuantity
        });
        return new ReservationResult(reservation.Id, offer.VariantId, offer.Sku, offer.UnitPrice, offer.Currency, reservation.Quantity, reservation.Status.ToString());
    }
}

public sealed record CommitStockCommand(Guid ReservationId) : ICommand<ReservationResult>;

public sealed class CommitStockCommandHandler : IRequestHandler<CommitStockCommand, ReservationResult>
{
    private readonly IStockReservationRepository _reservations;
    private readonly IInventoryStore _inventory;
    private readonly IOutboxWriter _outbox;
    private readonly IClock _clock;

    public CommitStockCommandHandler(IStockReservationRepository reservations, IInventoryStore inventory, IOutboxWriter outbox, IClock clock)
    {
        _reservations = reservations;
        _inventory = inventory;
        _outbox = outbox;
        _clock = clock;
    }

    public async Task<ReservationResult> Handle(CommitStockCommand command, CancellationToken cancellationToken)
    {
        var reservation = await _reservations.LockAsync(command.ReservationId, cancellationToken) ?? throw AppException.NotFound("Reservation was not found.");
        var offer = await _inventory.GetOfferAsync(reservation.VariantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
        if (reservation.Status == ReservationStatus.Committed)
            return new ReservationResult(reservation.Id, offer.VariantId, offer.Sku, offer.UnitPrice, offer.Currency, reservation.Quantity, reservation.Status.ToString());

        if (reservation.Status != ReservationStatus.Active)
            throw AppException.Conflict("reservation.state", "Only an active reservation can be committed.");

        var now = _clock.UtcNow;
        if (!await _inventory.TryCommitAsync(reservation.VariantId, reservation.Quantity, now, cancellationToken))
            throw AppException.Conflict("inventory.commit", "Reserved stock could not be committed.");

        reservation.Commit(now);
        var snapshot = await _inventory.GetSnapshotAsync(reservation.VariantId, cancellationToken) ?? throw AppException.NotFound("Variant was not found.");
        _outbox.Enqueue(new InventoryUpdatedIntegrationEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAt = now,
            AggregateId = offer.ProductId,
            AggregateVersion = snapshot.Version,
            VariantId = snapshot.VariantId,
            Sku = snapshot.Sku,
            Quantity = snapshot.Quantity,
            ReservedQuantity = snapshot.ReservedQuantity
        });
        return new ReservationResult(reservation.Id, offer.VariantId, offer.Sku, offer.UnitPrice, offer.Currency, reservation.Quantity, reservation.Status.ToString());
    }
}
