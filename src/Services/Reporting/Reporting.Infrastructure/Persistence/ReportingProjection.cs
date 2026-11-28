using System.Text.Json;
using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Infrastructure.Persistence;

public sealed class ReportingProjection : IEventProjection
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ReportingDbContext _db;

    public ReportingProjection(ReportingDbContext db) => _db = db;

    public async Task ApplyAsync(string routingKey, string json, Guid eventId, CancellationToken cancellationToken)
    {
        if (await _db.Inbox.AnyAsync(message => message.EventId == eventId, cancellationToken))
            return;

        switch (routingKey)
        {
            case "ProductCreatedIntegrationEvent":
            case "ProductUpdatedIntegrationEvent":
                await ApplyProductAsync(json, routingKey == "ProductCreatedIntegrationEvent", cancellationToken);
                break;
            case "ProductDeletedIntegrationEvent":
                await MarkDeletedAsync(JsonSerializer.Deserialize<ProductDeletedIntegrationEvent>(json, JsonOptions)!, cancellationToken);
                break;
            case "ProductPriceChangedIntegrationEvent":
                await ApplyPriceAsync(JsonSerializer.Deserialize<ProductPriceChangedIntegrationEvent>(json, JsonOptions)!, cancellationToken);
                break;
            case "InventoryUpdatedIntegrationEvent":
                await ApplyInventoryAsync(JsonSerializer.Deserialize<InventoryUpdatedIntegrationEvent>(json, JsonOptions)!, cancellationToken);
                break;
            case "OrderPlacedIntegrationEvent":
                await ApplyPlacedAsync(JsonSerializer.Deserialize<OrderPlacedIntegrationEvent>(json, JsonOptions)!, cancellationToken);
                break;
            case "OrderConfirmedIntegrationEvent":
                await ApplyConfirmedAsync(JsonSerializer.Deserialize<OrderConfirmedIntegrationEvent>(json, JsonOptions)!, cancellationToken);
                break;
            case "OrderCancelledIntegrationEvent":
                await ApplyCancelledAsync(JsonSerializer.Deserialize<OrderCancelledIntegrationEvent>(json, JsonOptions)!, cancellationToken);
                break;
            default:
                break;
        }

        _db.Inbox.Add(new InboxMessage { EventId = eventId, Type = routingKey, ProcessedAt = DateTime.UtcNow });
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            _db.ChangeTracker.Clear();
        }
    }

    private async Task ApplyProductAsync(string json, bool created, CancellationToken cancellationToken)
    {
        Guid productId;
        string name;
        string status;
        long version;
        IReadOnlyList<VariantSnapshot> variants;
        if (created)
        {
            var createdEvent = JsonSerializer.Deserialize<ProductCreatedIntegrationEvent>(json, JsonOptions)!;
            productId = createdEvent.AggregateId;
            name = createdEvent.Name;
            status = createdEvent.Status;
            version = createdEvent.AggregateVersion;
            variants = createdEvent.Variants.Select(variant => new VariantSnapshot(variant.VariantId, variant.Sku, variant.Amount, variant.Currency, variant.IsActive, variant.Quantity, variant.ReservedQuantity)).ToArray();
        }
        else
        {
            var updated = JsonSerializer.Deserialize<ProductUpdatedIntegrationEvent>(json, JsonOptions)!;
            productId = updated.AggregateId;
            name = updated.Name;
            status = updated.Status;
            version = updated.AggregateVersion;
            variants = [];
        }

        var entity = await _db.CatalogItems.Include(item => item.Variants).FirstOrDefaultAsync(item => item.ProductId == productId, cancellationToken);
        var item = entity is null ? CatalogItem.Create(productId) : ToItem(entity);
        if (!item.ApplyProduct(name, status, version, variants))
            return;

        CopyItem(entity, item);
    }

    private async Task MarkDeletedAsync(ProductDeletedIntegrationEvent deleted, CancellationToken cancellationToken)
    {
        var entity = await _db.CatalogItems.Include(item => item.Variants).FirstOrDefaultAsync(item => item.ProductId == deleted.AggregateId, cancellationToken);
        var item = entity is null ? CatalogItem.Create(deleted.AggregateId) : ToItem(entity);
        if (!item.MarkDeleted(deleted.AggregateVersion))
            return;

        CopyItem(entity, item);
    }

    private async Task ApplyPriceAsync(ProductPriceChangedIntegrationEvent price, CancellationToken cancellationToken)
    {
        var entity = await _db.CatalogItems.Include(item => item.Variants).FirstOrDefaultAsync(item => item.ProductId == price.AggregateId, cancellationToken);
        if (entity is null)
            return;

        var item = ToItem(entity);
        if (!item.ApplyPrice(price.VariantId, price.Amount, price.Currency, price.AggregateVersion))
            return;

        CopyItem(entity, item);
    }

    private async Task ApplyInventoryAsync(InventoryUpdatedIntegrationEvent inventory, CancellationToken cancellationToken)
    {
        var entity = await _db.CatalogItems.Include(item => item.Variants)
            .FirstOrDefaultAsync(item => item.Variants.Any(variant => variant.VariantId == inventory.VariantId), cancellationToken);
        if (entity is null)
            return;

        var item = ToItem(entity);
        if (!item.ApplyInventory(inventory.VariantId, inventory.Quantity, inventory.ReservedQuantity, inventory.AggregateVersion))
            return;

        CopyItem(entity, item);
    }

    private async Task ApplyPlacedAsync(OrderPlacedIntegrationEvent placed, CancellationToken cancellationToken)
    {
        var entity = await _db.Sales.Include(sale => sale.Lines).FirstOrDefaultAsync(sale => sale.OrderId == placed.AggregateId, cancellationToken);
        var sale = entity is null ? Sale.Create(placed.AggregateId) : ToSale(entity);
        var lines = placed.Lines.Select(line => new SaleLine(line.VariantId, line.Sku, line.ProductName, line.UnitPrice, line.Currency, line.Quantity)).ToArray();
        sale.ApplyPlaced(placed.CustomerId, placed.Total, placed.Currency, placed.OccurredAt, placed.AggregateVersion, lines);
        CopySale(entity, sale);
    }

    private async Task ApplyConfirmedAsync(OrderConfirmedIntegrationEvent confirmed, CancellationToken cancellationToken)
    {
        var entity = await _db.Sales.Include(sale => sale.Lines).FirstOrDefaultAsync(sale => sale.OrderId == confirmed.AggregateId, cancellationToken);
        var sale = entity is null ? Sale.Create(confirmed.AggregateId) : ToSale(entity);
        if (!sale.ApplyConfirmed(confirmed.CustomerId, confirmed.Total, confirmed.Currency, confirmed.OccurredAt, confirmed.AggregateVersion))
            return;

        CopySale(entity, sale);
    }

    private async Task ApplyCancelledAsync(OrderCancelledIntegrationEvent cancelled, CancellationToken cancellationToken)
    {
        var entity = await _db.Sales.Include(sale => sale.Lines).FirstOrDefaultAsync(sale => sale.OrderId == cancelled.AggregateId, cancellationToken);
        var sale = entity is null ? Sale.Create(cancelled.AggregateId) : ToSale(entity);
        if (!sale.ApplyCancelled(cancelled.CustomerId, cancelled.Reason, cancelled.OccurredAt, cancelled.AggregateVersion))
            return;

        CopySale(entity, sale);
    }

    private void CopyItem(CatalogItemEntity? entity, CatalogItem item)
    {
        entity ??= _db.CatalogItems.Local.FirstOrDefault(stored => stored.ProductId == item.ProductId);
        if (entity is null)
        {
            _db.CatalogItems.Add(new CatalogItemEntity
            {
                ProductId = item.ProductId,
                Name = item.Name,
                Status = item.Status,
                Version = item.Version,
                Variants = item.Variants.Select(variant => ToVariantEntity(variant, item.ProductId)).ToList()
            });
            return;
        }

        entity.Name = item.Name;
        entity.Status = item.Status;
        entity.Version = item.Version;
        var incoming = item.Variants.Select(variant => variant.VariantId).ToHashSet();
        foreach (var removed in entity.Variants.Where(variant => !incoming.Contains(variant.VariantId)).ToList())
        {
            entity.Variants.Remove(removed);
            _db.Remove(removed);
        }

        foreach (var variant in item.Variants)
        {
            var stored = entity.Variants.FirstOrDefault(candidate => candidate.VariantId == variant.VariantId);
            if (stored is null)
            {
                entity.Variants.Add(ToVariantEntity(variant, item.ProductId));
                continue;
            }

            stored.Sku = variant.Sku;
            stored.Amount = variant.Amount;
            stored.Currency = variant.Currency;
            stored.IsActive = variant.IsActive;
            stored.Quantity = variant.Quantity;
            stored.ReservedQuantity = variant.ReservedQuantity;
            stored.InventoryVersion = variant.InventoryVersion;
        }
    }

    private void CopySale(SaleEntity? entity, Sale sale)
    {
        entity ??= _db.Sales.Local.FirstOrDefault(stored => stored.OrderId == sale.OrderId);
        if (entity is null)
        {
            _db.Sales.Add(new SaleEntity
            {
                OrderId = sale.OrderId,
                CustomerId = sale.CustomerId,
                Status = sale.Status,
                Total = sale.Total,
                Currency = sale.Currency,
                CancelReason = sale.CancelReason,
                PlacedAt = sale.PlacedAt,
                ConfirmedAt = sale.ConfirmedAt,
                CancelledAt = sale.CancelledAt,
                Version = sale.Version,
                Lines = sale.Lines.Select(line => ToLineEntity(line, sale.OrderId)).ToList()
            });
            return;
        }

        entity.CustomerId = sale.CustomerId;
        entity.Status = sale.Status;
        entity.Total = sale.Total;
        entity.Currency = sale.Currency;
        entity.CancelReason = sale.CancelReason;
        entity.PlacedAt = sale.PlacedAt;
        entity.ConfirmedAt = sale.ConfirmedAt;
        entity.CancelledAt = sale.CancelledAt;
        entity.Version = sale.Version;
        if (entity.Lines.Count == 0)
            entity.Lines.AddRange(sale.Lines.Select(line => ToLineEntity(line, sale.OrderId)));
    }

    private static CatalogItem ToItem(CatalogItemEntity entity) =>
        CatalogItem.Restore(entity.ProductId, entity.Name, entity.Status, entity.Version, entity.Variants.Select(variant =>
            new CatalogVariant(variant.VariantId, variant.Sku, variant.Amount, variant.Currency, variant.IsActive, variant.Quantity, variant.ReservedQuantity, variant.InventoryVersion)));

    private static CatalogVariantEntity ToVariantEntity(CatalogVariant variant, Guid productId = default) => new()
    {
        VariantId = variant.VariantId,
        ProductId = productId,
        Sku = variant.Sku,
        Amount = variant.Amount,
        Currency = variant.Currency,
        IsActive = variant.IsActive,
        Quantity = variant.Quantity,
        ReservedQuantity = variant.ReservedQuantity,
        InventoryVersion = variant.InventoryVersion
    };

    private static Sale ToSale(SaleEntity entity) =>
        Sale.Restore(entity.OrderId, entity.CustomerId, entity.Status, entity.Total, entity.Currency, entity.CancelReason, entity.PlacedAt, entity.ConfirmedAt, entity.CancelledAt, entity.Version,
            entity.Lines.Select(line => new SaleLine(line.VariantId, line.Sku, line.ProductName, line.UnitPrice, line.Currency, line.Quantity)));

    private static SaleLineEntity ToLineEntity(SaleLine line, Guid orderId) => new()
    {
        OrderId = orderId,
        VariantId = line.VariantId,
        Sku = line.Sku,
        ProductName = line.ProductName,
        UnitPrice = line.UnitPrice,
        Currency = line.Currency,
        Quantity = line.Quantity
    };
}
