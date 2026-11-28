using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;

namespace Catalog.Domain.Catalog;

public sealed class Inventory
{
    private Inventory()
    {
    }

    public Guid Id { get; private set; }
    public Guid VariantId { get; private set; }
    public int Quantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public long Version { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public int Available => Quantity - ReservedQuantity;

    internal static Inventory Create(Guid variantId, int quantity, DateTime utcNow)
    {
        if (quantity < 0)
            throw new DomainException("inventory.quantity", "Inventory quantity cannot be negative.");

        return new Inventory
        {
            Id = Guid.CreateVersion7(),
            VariantId = variantId,
            Quantity = quantity,
            ReservedQuantity = 0,
            Version = 1,
            UpdatedAt = utcNow
        };
    }

    public void AdjustOnHand(int quantity, DateTime utcNow)
    {
        if (quantity < 0)
            throw new DomainException("inventory.quantity", "Inventory quantity cannot be negative.");

        if (quantity < ReservedQuantity)
            throw new DomainException("inventory.below_reserved", "On-hand quantity cannot drop below the reserved quantity.");

        Quantity = quantity;
        Version++;
        UpdatedAt = utcNow;
    }

    public void Reserve(int quantity, DateTime utcNow)
    {
        if (quantity <= 0)
            throw new DomainException("inventory.reservation_quantity", "Reservation quantity must be greater than zero.");

        if (Available < quantity)
            throw new InsufficientStockException();

        ReservedQuantity += quantity;
        Version++;
        UpdatedAt = utcNow;
    }

    public void Release(int quantity, DateTime utcNow)
    {
        if (quantity <= 0)
            throw new DomainException("inventory.reservation_quantity", "Release quantity must be greater than zero.");

        if (ReservedQuantity < quantity)
            throw new DomainException("inventory.release", "Cannot release more stock than is reserved.");

        ReservedQuantity -= quantity;
        Version++;
        UpdatedAt = utcNow;
    }

    public void Commit(int quantity, DateTime utcNow)
    {
        if (quantity <= 0)
            throw new DomainException("inventory.reservation_quantity", "Commit quantity must be greater than zero.");

        if (ReservedQuantity < quantity || Quantity < quantity)
            throw new DomainException("inventory.commit", "Cannot commit more stock than is reserved.");

        ReservedQuantity -= quantity;
        Quantity -= quantity;
        Version++;
        UpdatedAt = utcNow;
    }
}

public sealed class InsufficientStockException : DomainException
{
    public InsufficientStockException()
        : base("inventory.insufficient", "Insufficient stock to reserve the requested quantity.")
    {
    }
}
