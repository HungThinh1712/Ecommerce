using System.Text.RegularExpressions;
using Catalog.Domain.Common;
using Catalog.Domain.Constants;

namespace Catalog.Domain.ValueObjects;

public readonly record struct Sku
{
    public const int MaxLength = 64;

    public string Value { get; }

    public Sku(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(CatalogErrors.SkuRequired, "SKU is required.");

        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length is < 2 or > MaxLength || !Regex.IsMatch(normalized, "^[A-Z0-9][A-Z0-9_-]{1,63}$"))
            throw new DomainException(CatalogErrors.SkuFormat, "SKU must be 2-64 characters and contain only letters, digits, hyphens, or underscores.");

        Value = normalized;
    }

    public override string ToString() => Value;
}
