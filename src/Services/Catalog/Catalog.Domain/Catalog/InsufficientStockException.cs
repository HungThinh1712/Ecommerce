using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Catalog;

public sealed class InsufficientStockException : DomainException
{
    public InsufficientStockException()
        : base(CatalogErrors.InventoryInsufficient, "Insufficient stock to reserve the requested quantity.")
    {
    }
}
