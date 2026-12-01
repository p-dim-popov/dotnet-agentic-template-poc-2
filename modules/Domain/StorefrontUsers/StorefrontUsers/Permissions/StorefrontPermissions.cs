namespace StorefrontUsers.Permissions;

/// <summary>
/// The permissions of the Storefront app. Permissions are code: each one is a constant named <c>area:action</c>.
/// An endpoint requires one of these. Roles are data and hold a list of them.
/// </summary>
public static class StorefrontPermissions
{
    public const string CatalogBrowse = "catalog:browse";
    public const string OrdersPlace = "orders:place";
    public const string OrdersReadOwn = "orders:read-own";
    public const string OrdersCancelOwn = "orders:cancel-own";
    public const string ProfileEdit = "profile:edit";

    public static readonly IReadOnlyList<string> All =
    [
        CatalogBrowse,
        OrdersPlace,
        OrdersReadOwn,
        OrdersCancelOwn,
        ProfileEdit,
    ];
}
