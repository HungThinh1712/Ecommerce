using Catalog.Domain.Enums;

namespace Catalog.Api.Contracts;

public sealed record AttributeBody(string Name, string Code, AttributeDataType DataType, bool IsRequired, int SortOrder);
