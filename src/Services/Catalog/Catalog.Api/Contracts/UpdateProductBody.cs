using Catalog.Application.Catalog;

namespace Catalog.Api.Contracts;

public sealed record UpdateProductBody(string Name, string? Slug, string? Description, string? MetadataJson, Guid CategoryId, IReadOnlyList<AttributeInput>? Attributes);
