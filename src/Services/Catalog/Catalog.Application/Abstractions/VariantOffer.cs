using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public sealed record VariantOffer(
    Guid VariantId,
    Guid ProductId,
    string Sku,
    decimal UnitPrice,
    string Currency,
    bool VariantActive,
    string ProductStatus,
    bool ProductDeleted);
