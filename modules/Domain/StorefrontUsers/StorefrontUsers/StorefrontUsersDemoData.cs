using Microsoft.EntityFrameworkCore;
using Platform.Persistence;
using StorefrontUsers.Commands;

namespace StorefrontUsers;

/// <summary>The customer role and one test user per role. The admin role is required data and already exists.</summary>
internal sealed class StorefrontUsersDemoData(StorefrontUsersDbContext db) : IDemoData
{
    // Our user ids of the test users. Accounts' demo data creates the root accounts.
    private static readonly Guid Ada = new("a0000000-0000-7000-8000-000000000001");
    private static readonly Guid Sam = new("a0000000-0000-7000-8000-000000000002");
    private static readonly Guid Carol = new("a0000000-0000-7000-8000-000000000003");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Roles.AnyAsync(role => role.Name == RegisterStorefrontUserHandler.CustomerRole, cancellationToken))
        {
            return;
        }

        var admin = await db.Roles.SingleAsync(role => role.Name == StorefrontRole.Admin, cancellationToken);
        var customer = new StorefrontRole(
            RegisterStorefrontUserHandler.CustomerRole,
            [
                StorefrontPermissions.CatalogBrowse,
                StorefrontPermissions.OrdersPlace,
                StorefrontPermissions.OrdersReadOwn,
                StorefrontPermissions.OrdersCancelOwn,
                StorefrontPermissions.ProfileEdit,
            ]);

        var sam = new StorefrontUser(Sam, "Sam Shopkeeper", "sam@example.com");
        sam.SetRoles([admin.Id]);
        var carol = new StorefrontUser(Carol, "Carol Customer", "carol@example.com");
        carol.SetRoles([customer.Id]);

        // One person can hold a user record in several apps: Ada is a Backoffice admin and a Storefront customer.
        var ada = new StorefrontUser(Ada, "Ada Admin", "ada@example.com");
        ada.SetRoles([customer.Id]);

        db.Roles.Add(customer);
        db.Users.AddRange(sam, carol, ada);
        await db.SaveChangesAsync(cancellationToken);
    }
}
