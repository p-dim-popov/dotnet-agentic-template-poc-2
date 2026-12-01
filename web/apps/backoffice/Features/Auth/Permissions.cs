namespace Backoffice.Web.Features.Auth;

/// <summary>
/// The permission strings of the backoffice, as the backend defines them.
/// The app uses them only to hide controls. The backend does the enforcing.
/// </summary>
internal static class Permissions
{
    public const string CatalogRead = "catalog:read";
    public const string CatalogManage = "catalog:manage";
    public const string InventoryReceive = "inventory:receive";
    public const string OrdersRead = "orders:read";
    public const string OrdersShip = "orders:ship";
    public const string OrdersCancel = "orders:cancel";
    public const string UsersRead = "users:read";
    public const string UsersManage = "users:manage";
}
