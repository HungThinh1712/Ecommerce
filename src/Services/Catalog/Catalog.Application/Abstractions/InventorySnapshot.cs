using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public sealed record InventorySnapshot(
    Guid VariantId,
    string Sku,
    int Quantity,
    int ReservedQuantity,
    long Version);
