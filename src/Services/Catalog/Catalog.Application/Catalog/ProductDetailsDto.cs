namespace Catalog.Application.Catalog;

public sealed record ProductDetailsDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? MetadataJson,
    Guid CategoryId,
    string Status,
    long Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<VariantDto> Variants,
    IReadOnlyList<ImageDto> Images,
    IReadOnlyList<AttributeValueDto> Attributes);
