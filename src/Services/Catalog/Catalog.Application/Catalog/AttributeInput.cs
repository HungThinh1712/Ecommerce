namespace Catalog.Application.Catalog;

public sealed record AttributeInput(Guid DefinitionId, string Value, string? Metadata);
