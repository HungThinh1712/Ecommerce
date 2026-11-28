using Catalog.Domain.Attributes;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;

namespace Catalog.Domain.Catalog;

public sealed class ProductAttributeValue
{
    private ProductAttributeValue()
    {
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid DefinitionId { get; private set; }
    public string Value { get; private set; } = null!;
    public string? JsonMetadata { get; private set; }

    internal static ProductAttributeValue Create(
        Guid productId,
        Guid definitionId,
        AttributeDataType dataType,
        string rawValue,
        string? jsonMetadata)
    {
        return new ProductAttributeValue
        {
            Id = Guid.CreateVersion7(),
            ProductId = productId,
            DefinitionId = definitionId,
            Value = AttributeValueRules.Normalize(dataType, rawValue),
            JsonMetadata = AttributeValueRules.NormalizeMetadata(jsonMetadata)
        };
    }
}
