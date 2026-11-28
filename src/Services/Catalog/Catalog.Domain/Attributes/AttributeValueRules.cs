using Catalog.Domain.Common;
using Catalog.Domain.Enums;

namespace Catalog.Domain.Attributes;

public static class AttributeValueRules
{
    public const int MaxStringLength = 500;
    public const int MaxMetadataLength = 4000;

    public static string Normalize(AttributeDataType dataType, string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException("attribute.required", "Attribute value is required.");

        var value = raw.Trim();
        switch (dataType)
        {
            case AttributeDataType.String:
                if (value.Length > MaxStringLength)
                    throw new DomainException("attribute.length", "Attribute value is too long.");
                return value;
            case AttributeDataType.Number:
                if (!int.TryParse(value, out var number))
                    throw new DomainException("attribute.number", "Attribute value must be a whole number.");
                return number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            case AttributeDataType.Decimal:
                if (!decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var decimalValue))
                    throw new DomainException("attribute.decimal", "Attribute value must be a decimal number.");
                return decimalValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
            case AttributeDataType.Boolean:
                if (!bool.TryParse(value, out var boolean))
                    throw new DomainException("attribute.boolean", "Attribute value must be true or false.");
                return boolean ? "true" : "false";
            default:
                throw new DomainException("attribute.type", "Attribute data type is not supported.");
        }
    }

    public static string? NormalizeMetadata(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        if (json.Length > MaxMetadataLength)
            throw new DomainException("attribute.metadata_length", "Attribute metadata is too long.");

        try
        {
            using var _ = System.Text.Json.JsonDocument.Parse(json);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new DomainException("attribute.metadata_json", "Attribute metadata must be valid JSON.");
        }

        return json;
    }
}
