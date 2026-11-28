namespace Catalog.Application.Catalog;

public sealed record VariantDto(Guid Id, string Sku, string Name, decimal Price, string Currency, bool IsActive, bool InStock, int? AvailableQuantity);

public sealed record ImageDto(Guid Id, string Url, string? AltText, int SortOrder, bool IsPrimary);

public sealed record AttributeValueDto(Guid DefinitionId, string Value, string? Metadata);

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

public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string Status,
    Guid CategoryId,
    decimal? FromPrice,
    string? Currency,
    string? PrimaryImageUrl,
    bool InStock,
    long Version);

public sealed record CategoryDto(Guid Id, string Name, string Slug, string? Description, Guid? ParentCategoryId, long Version);

public sealed record AttributeDefinitionDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Code,
    string DataType,
    bool IsRequired,
    int SortOrder);

public sealed record ReservationResult(
    Guid ReservationId,
    Guid VariantId,
    string Sku,
    decimal UnitPrice,
    string Currency,
    int Quantity,
    string Status);

public sealed record VariantInput(string Sku, string Name, decimal Price, string Currency, int Quantity);

public sealed record ImageInput(string Url, string? AltText, int SortOrder, bool IsPrimary);

public sealed record AttributeInput(Guid DefinitionId, string Value, string? Metadata);

public sealed record TokenPairResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);
