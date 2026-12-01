namespace BackofficeUsers.Permissions;

/// <summary>
/// The permissions of the Backoffice app. Permissions are code: each one is a constant named <c>area:action</c>.
/// An endpoint requires one of these. Roles are data and hold a list of them.
/// </summary>
public static class BackofficePermissions
{
    public const string CatalogRead = "catalog:read";
    public const string CatalogManage = "catalog:manage";
    public const string InventoryReceive = "inventory:receive";
    public const string OrdersRead = "orders:read";
    public const string OrdersShip = "orders:ship";
    public const string OrdersCancel = "orders:cancel";
    public const string UsersRead = "users:read";
    public const string UsersManage = "users:manage";

    public static readonly IReadOnlyList<string> All =
    [
        CatalogRead,
        CatalogManage,
        InventoryReceive,
        OrdersRead,
        OrdersShip,
        OrdersCancel,
        UsersRead,
        UsersManage,
    ];
}
