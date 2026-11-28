using System.Text.RegularExpressions;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Catalog;

public sealed class ProductAttributeDefinition : AggregateRoot
{
    public const int MaxNameLength = 100;
    public const int MaxCodeLength = 64;

    private ProductAttributeDefinition()
    {
    }

    public Guid CategoryId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Code { get; private set; } = null!;
    public AttributeDataType DataType { get; private set; }
    public bool IsRequired { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public static ProductAttributeDefinition Create(
        Guid categoryId,
        string name,
        string code,
        AttributeDataType dataType,
        bool isRequired,
        int sortOrder,
        DateTime utcNow)
    {
        if (categoryId == Guid.Empty)
            throw new DomainException(CatalogErrors.AttributeCategory, "Attribute category is required.");

        return new ProductAttributeDefinition
        {
            Id = Guid.CreateVersion7(),
            CategoryId = categoryId,
            Name = RequireName(name),
            Code = NormalizeCode(code),
            DataType = dataType,
            IsRequired = isRequired,
            SortOrder = RequireSort(sortOrder),
            CreatedAt = utcNow
        };
    }

    public void Update(string name, bool isRequired, int sortOrder, DateTime utcNow)
    {
        Name = RequireName(name);
        IsRequired = isRequired;
        SortOrder = RequireSort(sortOrder);
        UpdatedAt = utcNow;
    }

    private static string RequireName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(CatalogErrors.AttributeName, "Attribute name is required.");

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainException(CatalogErrors.AttributeNameLength, "Attribute name cannot exceed 100 characters.");

        return trimmed;
    }

    public static string NormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException(CatalogErrors.AttributeCodeRequired, "Attribute code is required.");

        var normalized = code.Trim().ToLowerInvariant();
        if (normalized.Length > MaxCodeLength || !Regex.IsMatch(normalized, "^[a-z][a-z0-9_]*$"))
            throw new DomainException(CatalogErrors.AttributeCodeFormat, "Attribute code must start with a letter and contain only lowercase letters, digits, or underscores.");

        return normalized;
    }

    private static int RequireSort(int sortOrder)
    {
        if (sortOrder < 0)
            throw new DomainException(CatalogErrors.AttributeSort, "Attribute sort order cannot be negative.");

        return sortOrder;
    }
}
