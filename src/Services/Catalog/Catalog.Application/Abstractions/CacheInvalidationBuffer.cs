namespace Catalog.Application.Abstractions;

public sealed class CacheInvalidationBuffer
{
    public bool ProductsChanged { get; private set; }
    public bool CategoriesChanged { get; private set; }
    public HashSet<Guid> ProductIds { get; } = [];

    public void ProductChanged(Guid productId)
    {
        ProductsChanged = true;
        ProductIds.Add(productId);
    }

    public void MarkCategoriesChanged() => CategoriesChanged = true;
}
