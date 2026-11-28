using Identity.Domain.Enums;

namespace Identity.Domain.Constants;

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

    public static IReadOnlyCollection<string> For(UserRole role) => role switch
    {
        UserRole.Admin => All,
        UserRole.ProductManager =>
        [
            ProductRead,
            ProductCreate,
            ProductUpdate,
            ProductDelete,
            CategoryManage
        ],
        UserRole.InventoryManager => [ProductRead, InventoryRead, InventoryUpdate],
        UserRole.Viewer => [ProductRead, InventoryRead],
        UserRole.Customer => [ProductRead],
        _ => []
    };

    public static IReadOnlyCollection<string> For(IEnumerable<UserRole> roles) =>
        roles.SelectMany(For).Distinct(StringComparer.Ordinal).ToArray();

    public static bool CanViewUnpublished(IEnumerable<UserRole> roles) =>
        roles.Any(role => role is UserRole.Admin or UserRole.ProductManager or UserRole.InventoryManager or UserRole.Viewer);
}
