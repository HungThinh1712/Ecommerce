namespace Catalog.Api.Contracts;

public sealed record VariantBody(string Sku, string Name, decimal Price, string Currency, int Quantity);
