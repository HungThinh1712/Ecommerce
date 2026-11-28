using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Events;
using Catalog.Domain.ValueObjects;

namespace Catalog.Domain.Catalog;

public sealed class Product : AggregateRoot
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 4000;
    public const int MaxMetadataLength = 8000;

    private readonly List<ProductVariant> _variants = [];
    private readonly List<ProductImage> _images = [];
    private readonly List<ProductAttributeValue> _attributeValues = [];

    private Product()
    {
    }

    public string Name { get; private set; } = null!;
    public Slug Slug { get; private set; }
    public string? Description { get; private set; }
    public string? MetadataJson { get; private set; }
    public Guid CategoryId { get; private set; }
    public ProductStatus Status { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public long Version { get; private set; }

    public IReadOnlyCollection<ProductVariant> Variants => _variants;
    public IReadOnlyCollection<ProductImage> Images => _images;
    public IReadOnlyCollection<ProductAttributeValue> AttributeValues => _attributeValues;

    public static Product Create(string name, Slug slug, string? description, string? metadataJson, Guid categoryId, DateTime utcNow)
    {
        var product = new Product
        {
            Id = Guid.CreateVersion7(),
            Name = RequireName(name),
            Slug = slug,
            Description = NormalizeDescription(description),
            CategoryId = RequireCategory(categoryId),
            Status = ProductStatus.Draft,
            CreatedAt = utcNow,
            Version = 1
        };
        product.SetMetadata(metadataJson);
        return product;
    }

    public void CompleteCreation()
    {
        Raise(new ProductCreatedDomainEvent(
            Guid.CreateVersion7(),
            CreatedAt,
            Id,
            Name,
            Slug.Value,
            CategoryId,
            Status.ToString(),
            Version,
            SnapshotVariants()));
    }

    public ProductVariant AddVariant(Sku sku, string name, Money price, int quantity, DateTime utcNow, bool announce = true)
    {
        EnsureMutable();
        if (_variants.Any(variant => variant.Sku == sku))
            throw new DomainException("sku.duplicate", "SKU must be unique within the product.");

        var variant = ProductVariant.Create(Id, sku, name, price, quantity, utcNow);
        _variants.Add(variant);
        Touch(utcNow);
        if (announce)
        {
            RaiseUpdated(utcNow);
            Raise(new ProductPriceChangedDomainEvent(Guid.CreateVersion7(), utcNow, Id, variant.Id, variant.Sku.Value, price.Amount, price.Currency, Version));
            Raise(new InventoryUpdatedDomainEvent(Guid.CreateVersion7(), utcNow, Id, variant.Id, variant.Sku.Value, variant.Inventory.Quantity, variant.Inventory.ReservedQuantity, Version));
        }
        return variant;
    }

    public void UpdateVariant(Guid variantId, string name, Money price, bool isActive, DateTime utcNow)
    {
        EnsureMutable();
        var variant = GetVariant(variantId);
        var wasActive = variant.IsActive;
        var renamed = variant.Rename(name, utcNow);
        var priceChanged = variant.ChangePrice(price, utcNow);
        variant.SetActive(isActive, utcNow);

        if (!renamed && !priceChanged && wasActive == isActive)
            return;

        Touch(utcNow);
        RaiseUpdated(utcNow);
        if (priceChanged)
        {
            Raise(new ProductPriceChangedDomainEvent(
                Guid.CreateVersion7(),
                utcNow,
                Id,
                variant.Id,
                variant.Sku.Value,
                price.Amount,
                price.Currency,
                Version));
        }
    }

    public void AdjustVariantStock(Guid variantId, int quantity, DateTime utcNow)
    {
        EnsureMutable();
        GetVariant(variantId).AdjustStock(quantity, utcNow);
        Touch(utcNow);
    }

    public void RemoveVariant(Guid variantId, DateTime utcNow)
    {
        EnsureMutable();
        var variant = GetVariant(variantId);
        if (variant.Inventory.ReservedQuantity > 0)
            throw new DomainException("variant.reserved", "Cannot delete a variant that has reserved stock.");

        if (Status == ProductStatus.Active && _variants.Count(item => item.IsActive && item.Id != variantId) == 0)
            throw new DomainException("variant.last_active", "An active product must keep at least one active variant.");

        _variants.Remove(variant);
        Touch(utcNow);
        RaiseUpdated(utcNow);
    }

    public ProductImage AddImage(string url, string? altText, int sortOrder, bool isPrimary, DateTime utcNow, bool announce = true)
    {
        EnsureMutable();
        if (sortOrder < 0)
            throw new DomainException("image.sort", "Image sort order cannot be negative.");

        if (isPrimary || _images.Count == 0)
        {
            foreach (var image in _images)
                image.SetPrimary(false);
            isPrimary = true;
        }

        var created = ProductImage.Create(Id, url, altText, sortOrder, isPrimary);
        _images.Add(created);
        Touch(utcNow);
        if (announce)
            RaiseUpdated(utcNow);
        return created;
    }

    public void RemoveImage(Guid imageId, DateTime utcNow)
    {
        EnsureMutable();
        var image = _images.FirstOrDefault(item => item.Id == imageId)
            ?? throw new DomainException("image.not_found", "Image was not found on this product.");

        _images.Remove(image);
        if (image.IsPrimary && _images.Count > 0)
            _images.OrderBy(item => item.SortOrder).First().SetPrimary(true);

        Touch(utcNow);
        RaiseUpdated(utcNow);
    }

    public void ReplaceAttributes(
        IReadOnlyCollection<(Guid DefinitionId, AttributeDataType DataType, string Value, string? Metadata)> values,
        IReadOnlySet<Guid> requiredDefinitionIds,
        DateTime utcNow,
        bool announce = true)
    {
        EnsureMutable();
        if (values.Count > 50)
            throw new DomainException("attribute.count", "A product cannot have more than 50 attribute values.");

        var duplicates = values.GroupBy(value => value.DefinitionId).FirstOrDefault(group => group.Count() > 1);
        if (duplicates is not null)
            throw new DomainException("attribute.duplicate", "Each attribute can be set only once.");

        var supplied = values.Select(value => value.DefinitionId).ToHashSet();
        if (requiredDefinitionIds.Any(id => !supplied.Contains(id)))
            throw new DomainException("attribute.required_missing", "Required category attributes must be supplied.");

        _attributeValues.Clear();
        foreach (var value in values)
        {
            _attributeValues.Add(ProductAttributeValue.Create(Id, value.DefinitionId, value.DataType, value.Value, value.Metadata));
        }

        Touch(utcNow);
        if (announce)
            RaiseUpdated(utcNow);
    }

    public void UpdateDetails(string name, Slug slug, string? description, string? metadataJson, Guid categoryId, DateTime utcNow)
    {
        EnsureMutable();
        Name = RequireName(name);
        Slug = slug;
        Description = NormalizeDescription(description);
        SetMetadata(metadataJson);
        CategoryId = RequireCategory(categoryId);
        Touch(utcNow);
        RaiseUpdated(utcNow);
    }

    public void ChangeStatus(ProductStatus status, DateTime utcNow)
    {
        EnsureMutable();
        if (Status == status)
            return;

        if (!CanTransition(Status, status))
            throw new InvalidStatusTransitionException(Status, status);

        if (status == ProductStatus.Active && !_variants.Any(variant => variant.IsActive))
            throw new DomainException("product.activation", "A product needs an active variant before it can be published.");

        Status = status;
        Touch(utcNow);
        RaiseUpdated(utcNow);
    }

    public void SoftDelete(DateTime utcNow)
    {
        if (IsDeleted)
            return;

        if (_variants.Any(variant => variant.Inventory.ReservedQuantity > 0))
            throw new DomainException("product.reserved", "Cannot delete a product that has reserved stock.");

        IsDeleted = true;
        DeletedAt = utcNow;
        Slug = Slug.WithSuffix($"deleted-{Id.ToString("N")[..8]}");
        Touch(utcNow);
        Raise(new ProductDeletedDomainEvent(Guid.CreateVersion7(), utcNow, Id, Version));
    }

    public static bool CanTransition(ProductStatus from, ProductStatus to) => (from, to) switch
    {
        (ProductStatus.Draft, ProductStatus.Active) => true,
        (ProductStatus.Draft, ProductStatus.Archived) => true,
        (ProductStatus.Active, ProductStatus.Inactive) => true,
        (ProductStatus.Active, ProductStatus.Archived) => true,
        (ProductStatus.Inactive, ProductStatus.Active) => true,
        (ProductStatus.Inactive, ProductStatus.Archived) => true,
        _ => false
    };

    private void EnsureMutable()
    {
        if (IsDeleted)
            throw new DomainException("product.deleted", "Deleted products cannot be changed.");

        if (Status == ProductStatus.Archived)
            throw new DomainException("product.archived", "Archived products cannot be changed.");
    }

    private void Touch(DateTime utcNow)
    {
        UpdatedAt = utcNow;
        Version++;
    }

    private void RaiseUpdated(DateTime utcNow)
    {
        Raise(new ProductUpdatedDomainEvent(
            Guid.CreateVersion7(),
            utcNow,
            Id,
            Name,
            Slug.Value,
            CategoryId,
            Status.ToString(),
            Version));
    }

    private List<VariantSnapshot> SnapshotVariants() =>
        _variants.Select(variant => new VariantSnapshot(
            variant.Id,
            variant.Sku.Value,
            variant.Price.Amount,
            variant.Price.Currency,
            variant.Inventory.Quantity,
            variant.Inventory.ReservedQuantity,
            variant.IsActive)).ToList();

    private ProductVariant GetVariant(Guid variantId) =>
        _variants.FirstOrDefault(variant => variant.Id == variantId)
        ?? throw new DomainException("variant.not_found", "Variant was not found on this product.");

    private void SetMetadata(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            MetadataJson = null;
            return;
        }

        if (json.Length > MaxMetadataLength)
            throw new DomainException("product.metadata_length", "Product metadata cannot exceed 8000 characters.");

        try
        {
            using var _ = System.Text.Json.JsonDocument.Parse(json);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new DomainException("product.metadata_json", "Product metadata must be valid JSON.");
        }

        MetadataJson = json;
    }

    private static string RequireName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("product.name", "Product name is required.");

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainException("product.name_length", "Product name cannot exceed 200 characters.");

        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > MaxDescriptionLength)
            throw new DomainException("product.description_length", "Product description cannot exceed 4000 characters.");

        return trimmed;
    }

    private static Guid RequireCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
            throw new DomainException("product.category", "Category is required.");

        return categoryId;
    }
}

public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(ProductStatus from, ProductStatus to)
        : base("product.status_transition", $"Cannot change product status from {from} to {to}.")
    {
    }
}
