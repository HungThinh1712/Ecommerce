using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Domain.Common;
using Catalog.Domain.Events;
using Catalog.Infrastructure.Persistence;
using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Catalog.Infrastructure.Messaging;

public sealed class IntegrationEventMapper : IIntegrationEventMapper
{
    public IntegrationEvent Map(IDomainEvent domainEvent) => domainEvent switch
    {
        ProductCreatedDomainEvent created => new ProductCreatedIntegrationEvent
        {
            EventId = created.EventId,
            OccurredAt = created.OccurredAt,
            AggregateId = created.ProductId,
            AggregateVersion = created.Version,
            Name = created.Name,
            Slug = created.Slug,
            CategoryId = created.CategoryId,
            Status = created.Status,
            Variants = created.Variants.Select(variant => new ProductVariantContract(variant.VariantId, variant.Sku, variant.Amount, variant.Currency, variant.Quantity, variant.ReservedQuantity, variant.IsActive)).ToArray()
        },
        ProductUpdatedDomainEvent updated => new ProductUpdatedIntegrationEvent
        {
            EventId = updated.EventId,
            OccurredAt = updated.OccurredAt,
            AggregateId = updated.ProductId,
            AggregateVersion = updated.Version,
            Name = updated.Name,
            Slug = updated.Slug,
            CategoryId = updated.CategoryId,
            Status = updated.Status
        },
        ProductDeletedDomainEvent deleted => new ProductDeletedIntegrationEvent
        {
            EventId = deleted.EventId,
            OccurredAt = deleted.OccurredAt,
            AggregateId = deleted.ProductId,
            AggregateVersion = deleted.Version
        },
        ProductPriceChangedDomainEvent price => new ProductPriceChangedIntegrationEvent
        {
            EventId = price.EventId,
            OccurredAt = price.OccurredAt,
            AggregateId = price.ProductId,
            AggregateVersion = price.Version,
            VariantId = price.VariantId,
            Sku = price.Sku,
            Amount = price.Amount,
            Currency = price.Currency
        },
        InventoryUpdatedDomainEvent inventory => new InventoryUpdatedIntegrationEvent
        {
            EventId = inventory.EventId,
            OccurredAt = inventory.OccurredAt,
            AggregateId = inventory.ProductId,
            AggregateVersion = inventory.Version,
            VariantId = inventory.VariantId,
            Sku = inventory.Sku,
            Quantity = inventory.Quantity,
            ReservedQuantity = inventory.ReservedQuantity
        },
        _ => throw new InvalidOperationException($"No integration event mapping exists for {domainEvent.GetType().Name}.")
    };
}
