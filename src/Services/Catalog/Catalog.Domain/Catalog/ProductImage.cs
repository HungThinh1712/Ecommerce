using Catalog.Domain.Common;
using Catalog.Domain.Constants;

namespace Catalog.Domain.Catalog;

public sealed class ProductImage
{
    private ProductImage()
    {
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string Url { get; private set; } = null!;
    public string? AltText { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsPrimary { get; private set; }

    internal static ProductImage Create(Guid productId, string url, string? altText, int sortOrder, bool isPrimary)
    {
        return new ProductImage
        {
            Id = Guid.CreateVersion7(),
            ProductId = productId,
            Url = RequireUrl(url),
            AltText = NormalizeAlt(altText),
            SortOrder = sortOrder,
            IsPrimary = isPrimary
        };
    }

    internal void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;

    private static string RequireUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new DomainException(CatalogErrors.ImageUrl, "Image URL is required.");

        var trimmed = url.Trim();
        if (trimmed.Length > 2048 || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new DomainException(CatalogErrors.ImageUrl, "Image URL must be an absolute http or https URL.");

        return trimmed;
    }

    private static string? NormalizeAlt(string? altText)
    {
        if (string.IsNullOrWhiteSpace(altText))
            return null;

        var trimmed = altText.Trim();
        if (trimmed.Length > 300)
            throw new DomainException(CatalogErrors.ImageAlt, "Image alt text cannot exceed 300 characters.");

        return trimmed;
    }
}
