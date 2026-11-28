namespace Catalog.Api.Contracts;

public sealed record ImageBody(string Url, string? AltText, int SortOrder, bool IsPrimary);
