using System.Text.RegularExpressions;
using Catalog.Domain.Common;
using Catalog.Domain.Constants;

namespace Catalog.Domain.ValueObjects;

public readonly record struct Slug
{
    public const int MaxLength = 180;

    public string Value { get; }

    public Slug(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(CatalogErrors.SlugRequired, "Slug is required.");

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length is < 2 or > MaxLength || !Regex.IsMatch(normalized, "^[a-z0-9]+(?:-[a-z0-9]+)*$"))
            throw new DomainException(CatalogErrors.SlugFormat, "Slug must be lowercase words separated by hyphens.");

        Value = normalized;
    }

    public static Slug FromName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(CatalogErrors.SlugName, "A name is required to generate a slug.");

        var slug = name.Trim().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9]+", "-").Trim('-');
        if (slug.Length > MaxLength)
            slug = slug[..MaxLength].Trim('-');

        return new Slug(slug);
    }

    public Slug WithSuffix(string suffix)
    {
        var budget = MaxLength - suffix.Length - 1;
        var head = Value.Length <= budget ? Value : Value[..budget].Trim('-');
        return new Slug($"{head}-{suffix}");
    }

    public override string ToString() => Value;
}
