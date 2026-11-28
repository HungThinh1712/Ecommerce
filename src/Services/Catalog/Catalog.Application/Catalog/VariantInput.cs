namespace Catalog.Application.Catalog;

public sealed record VariantInput(string Sku, string Name, decimal Price, string Currency, int Quantity);
