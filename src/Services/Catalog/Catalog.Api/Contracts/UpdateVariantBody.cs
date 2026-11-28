namespace Catalog.Api.Contracts;

public sealed record UpdateVariantBody(string Name, decimal Price, string Currency, bool IsActive);
