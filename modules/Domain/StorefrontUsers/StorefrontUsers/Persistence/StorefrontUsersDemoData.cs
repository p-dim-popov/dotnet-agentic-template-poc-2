using Microsoft.EntityFrameworkCore;
using Platform.Persistence;
using StorefrontUsers.Domain;
using StorefrontUsers.Features;
using StorefrontUsers.Permissions;

namespace StorefrontUsers.Persistence;

/// <summary>The admin role, which holds every permission of the app, the customer role, and one test user per role.</summary>
internal sealed class StorefrontUsersDemoData(StorefrontUsersDbContext db) : IDemoData
{
    // Our user ids of the test users. Integration.Identity's demo data creates the root accounts.
    private static readonly Guid Ada = new("a0000000-0000-7000-8000-000000000001");
    private static readonly Guid Sam = new("a0000000-0000-7000-8000-000000000002");
    private static readonly Guid Carol = new("a0000000-0000-7000-8000-000000000003");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Roles.AnyAsync(cancellationToken))
        {
            return;
        }

        var admin = new StorefrontRole("Admin", StorefrontPermissions.All);
        var customer = new StorefrontRole(
            UserSignedInHandler.CustomerRole,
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

        db.Roles.AddRange(admin, customer);
        db.Users.AddRange(sam, carol, ada);
        await db.SaveChangesAsync(cancellationToken);
    }
}
