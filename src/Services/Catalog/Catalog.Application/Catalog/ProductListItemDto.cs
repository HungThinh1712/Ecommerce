namespace Catalog.Application.Catalog;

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
