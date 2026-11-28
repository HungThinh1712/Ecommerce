namespace Catalog.Api.Contracts;

public sealed record CreateCategoryBody(string Name, string? Slug, string? Description, Guid? ParentCategoryId);
