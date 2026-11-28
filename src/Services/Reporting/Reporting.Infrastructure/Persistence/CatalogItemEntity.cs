using Microsoft.EntityFrameworkCore;

namespace Reporting.Infrastructure.Persistence;

public sealed class CatalogItemEntity
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public long Version { get; set; }
    public List<CatalogVariantEntity> Variants { get; set; } = [];
}
