namespace Catalog.Application.Abstractions;

public static class CacheKeys
{
    public const string ProductPrefix = "catalog:product:";
    public const string ListingVersion = "catalog:listings:version";
    public const string CategoryVersion = "catalog:categories:version";
    public const string CategoryPrefix = "catalog:category:";
    public const string CategoryListPrefix = "catalog:categories:";
    public static readonly TimeSpan ProductTtl = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan CategoryTtl = TimeSpan.FromMinutes(10);
}
