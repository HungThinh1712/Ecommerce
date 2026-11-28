namespace Catalog.Api.Contracts;

public sealed record UpdateAttributeBody(string Name, bool IsRequired, int SortOrder);
