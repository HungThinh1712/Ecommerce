namespace Catalog.Api.Contracts;

public sealed record UpdateCategoryBody(string Name, string? Slug, string? Description, Guid? ParentCategoryId);
