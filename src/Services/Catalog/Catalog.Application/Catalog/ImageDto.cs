namespace Catalog.Application.Catalog;

public sealed record ImageDto(Guid Id, string Url, string? AltText, int SortOrder, bool IsPrimary);
