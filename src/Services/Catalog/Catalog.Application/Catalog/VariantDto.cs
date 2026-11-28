namespace Catalog.Application.Catalog;

public sealed record VariantDto(Guid Id, string Sku, string Name, decimal Price, string Currency, bool IsActive, bool InStock, int? AvailableQuantity);
