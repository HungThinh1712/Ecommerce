using Catalog.Domain.Common;
using Catalog.Domain.Enums;

namespace Catalog.Domain.Catalog;

public sealed class StockReservation : AggregateRoot
{
    private StockReservation()
    {
    }

    public Guid VariantId { get; private set; }
    public int Quantity { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public static StockReservation Create(Guid reservationId, Guid variantId, int quantity, DateTime utcNow)
    {
        if (reservationId == Guid.Empty)
            throw new DomainException("reservation.id", "Reservation id is required.");

        if (variantId == Guid.Empty)
            throw new DomainException("reservation.variant", "Variant is required.");

        if (quantity <= 0)
            throw new DomainException("reservation.quantity", "Reservation quantity must be greater than zero.");

        return new StockReservation
        {
            Id = reservationId,
            VariantId = variantId,
            Quantity = quantity,
            Status = ReservationStatus.Active,
            CreatedAt = utcNow
        };
    }

    public void Release(DateTime utcNow)
    {
        if (Status == ReservationStatus.Released)
            return;

        if (Status != ReservationStatus.Active)
            throw new DomainException("reservation.state", "Only an active reservation can be released.");

        Status = ReservationStatus.Released;
        UpdatedAt = utcNow;
    }

    public void Commit(DateTime utcNow)
    {
        if (Status == ReservationStatus.Committed)
            return;

        if (Status != ReservationStatus.Active)
            throw new DomainException("reservation.state", "Only an active reservation can be committed.");

        Status = ReservationStatus.Committed;
        UpdatedAt = utcNow;
    }
}
