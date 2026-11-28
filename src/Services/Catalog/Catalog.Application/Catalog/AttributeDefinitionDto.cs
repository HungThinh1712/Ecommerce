namespace Catalog.Application.Catalog;

public sealed record AttributeDefinitionDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Code,
    string DataType,
    bool IsRequired,
    int SortOrder);
