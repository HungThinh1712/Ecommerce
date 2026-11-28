namespace Catalog.Domain.Constants;

public static class Permissions
{
    public const string ProductRead = "Product.Read";
    public const string ProductCreate = "Product.Create";
    public const string ProductUpdate = "Product.Update";
    public const string ProductDelete = "Product.Delete";
    public const string InventoryRead = "Inventory.Read";
    public const string InventoryUpdate = "Inventory.Update";
    public const string CategoryManage = "Category.Manage";

    public static readonly IReadOnlyList<string> All =
    [
        ProductRead,
        ProductCreate,
        ProductUpdate,
        ProductDelete,
        InventoryRead,
        InventoryUpdate,
        CategoryManage
    ];
}
