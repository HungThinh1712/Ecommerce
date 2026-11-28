namespace Catalog.Application.Common;

public static class ETags
{
    public static string Format(long version) => $"\"{version}\"";

    public static bool TryParse(string? header, out long version)
    {
        version = 0;
        if (string.IsNullOrWhiteSpace(header))
            return false;

        var value = header.Trim();
        if (value.StartsWith("W/", StringComparison.OrdinalIgnoreCase) || value.Contains(','))
            return false;

        value = value.Trim('"');
        return long.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out version)
            && version > 0;
    }
}
