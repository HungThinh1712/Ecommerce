using MongoDB.Driver;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Persistence;

public sealed class ProductProjectionDocument
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public long Version { get; set; }
    public List<VariantProjectionDocument> Variants { get; set; } = [];
}
