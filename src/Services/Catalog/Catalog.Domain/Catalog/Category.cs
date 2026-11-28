using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Catalog;

public sealed class Category : AggregateRoot
{
    public const int MaxNameLength = 150;
    public const int MaxDescriptionLength = 2000;

    private Category()
    {
    }

    public string Name { get; private set; } = null!;
    public Slug Slug { get; private set; }
    public string? Description { get; private set; }
    public Guid? ParentCategoryId { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public long Version { get; private set; }

    public static Category Create(string name, Slug slug, string? description, Guid? parentCategoryId, DateTime utcNow)
    {
        return new Category
        {
            Id = Guid.CreateVersion7(),
            Name = RequireName(name),
            Slug = slug,
            Description = NormalizeDescription(description),
            ParentCategoryId = parentCategoryId,
            CreatedAt = utcNow,
            Version = 1
        };
    }

    public void Update(string name, Slug slug, string? description, Guid? parentCategoryId, DateTime utcNow)
    {
        EnsureMutable();
        if (parentCategoryId == Id)
            throw new DomainException(CatalogErrors.CategoryParent, "A category cannot be its own parent.");

        Name = RequireName(name);
        Slug = slug;
        Description = NormalizeDescription(description);
        ParentCategoryId = parentCategoryId;
        Touch(utcNow);
    }

    public void SoftDelete(DateTime utcNow)
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = utcNow;
        Slug = Slug.WithSuffix($"deleted-{Id.ToString("N")[..8]}");
        Touch(utcNow);
    }

    private void EnsureMutable()
    {
        if (IsDeleted)
            throw new DomainException(CatalogErrors.CategoryDeleted, "Deleted categories cannot be changed.");
    }

    private void Touch(DateTime utcNow)
    {
        UpdatedAt = utcNow;
        Version++;
    }

    private static string RequireName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(CatalogErrors.CategoryName, "Category name is required.");

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainException(CatalogErrors.CategoryNameLength, "Category name cannot exceed 150 characters.");

        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > MaxDescriptionLength)
            throw new DomainException(CatalogErrors.CategoryDescriptionLength, "Category description cannot exceed 2000 characters.");

        return trimmed;
    }
}
