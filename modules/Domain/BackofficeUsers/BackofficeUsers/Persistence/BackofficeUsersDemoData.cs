using BackofficeUsers.Domain;
using BackofficeUsers.Permissions;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace BackofficeUsers.Persistence;

/// <summary>The admin role, which holds every permission of the app, and one test user for it.</summary>
internal sealed class BackofficeUsersDemoData(BackofficeUsersDbContext db) : IDemoData
{
    // Our user id of the test user "ada". Integration.Identity's demo data creates the root account.
    private static readonly Guid Ada = new("a0000000-0000-7000-8000-000000000001");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Roles.AnyAsync(cancellationToken))
        {
            return;
        }

        var admin = new BackofficeRole("Admin", BackofficePermissions.All);
        var ada = new BackofficeUser(Ada, "Ada Admin", "ada@example.com");
        ada.SetRoles([admin.Id]);

        db.Roles.Add(admin);
        db.Users.Add(ada);
        await db.SaveChangesAsync(cancellationToken);
    }
}
