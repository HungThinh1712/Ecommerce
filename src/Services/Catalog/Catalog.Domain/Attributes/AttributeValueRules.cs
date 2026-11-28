using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Attributes;

public static class AttributeValueRules
{
    public const int MaxStringLength = 500;
    public const int MaxMetadataLength = 4000;

    public static string Normalize(AttributeDataType dataType, string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new DomainException(CatalogErrors.AttributeRequired, "Attribute value is required.");

        var value = raw.Trim();
        switch (dataType)
        {
            case AttributeDataType.String:
                if (value.Length > MaxStringLength)
                    throw new DomainException(CatalogErrors.AttributeLength, "Attribute value is too long.");
                return value;
            case AttributeDataType.Number:
                if (!int.TryParse(value, out var number))
                    throw new DomainException(CatalogErrors.AttributeNumber, "Attribute value must be a whole number.");
                return number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            case AttributeDataType.Decimal:
                if (!decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var decimalValue))
                    throw new DomainException(CatalogErrors.AttributeDecimal, "Attribute value must be a decimal number.");
                return decimalValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
            case AttributeDataType.Boolean:
                if (!bool.TryParse(value, out var boolean))
                    throw new DomainException(CatalogErrors.AttributeBoolean, "Attribute value must be true or false.");
                return boolean ? "true" : "false";
            default:
                throw new DomainException(CatalogErrors.AttributeType, "Attribute data type is not supported.");
        }
    }

    public static string? NormalizeMetadata(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        if (json.Length > MaxMetadataLength)
            throw new DomainException(CatalogErrors.AttributeMetadataLength, "Attribute metadata is too long.");

        try
        {
            using var _ = System.Text.Json.JsonDocument.Parse(json);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new DomainException(CatalogErrors.AttributeMetadataJson, "Attribute metadata must be valid JSON.");
        }

        return json;
    }
}
