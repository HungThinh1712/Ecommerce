namespace Catalog.Application.Catalog;

public sealed record AttributeValueDto(Guid DefinitionId, string Value, string? Metadata);
