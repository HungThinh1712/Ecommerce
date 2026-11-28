using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;
using FluentValidation;
using MediatR;
using Catalog.Domain.Constants;

namespace Catalog.Application.Catalog.Inventory;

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
            throw AppException.Conflict(CatalogErrors.ReservationState, "Only an active reservation can be released.");

        var now = _clock.UtcNow;
        if (!await _inventory.TryReleaseAsync(reservation.VariantId, reservation.Quantity, now, cancellationToken))
            throw AppException.Conflict(CatalogErrors.InventoryRelease, "Reserved stock could not be released.");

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
