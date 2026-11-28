using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Events;
using Catalog.Domain.ValueObjects;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Catalog;

public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(ProductStatus from, ProductStatus to)
        : base(CatalogErrors.ProductStatusTransition, $"Cannot change product status from {from} to {to}.")
    {
    }
}
