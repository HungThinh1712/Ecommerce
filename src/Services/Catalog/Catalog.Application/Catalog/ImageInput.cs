namespace Catalog.Application.Catalog;

public sealed record ImageInput(string Url, string? AltText, int SortOrder, bool IsPrimary);
