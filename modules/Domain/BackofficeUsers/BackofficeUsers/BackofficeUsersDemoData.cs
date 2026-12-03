using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace BackofficeUsers;

/// <summary>One test user for the admin role. The role itself is required data and already exists.</summary>
internal sealed class BackofficeUsersDemoData(BackofficeUsersDbContext db) : IDemoData
{
    // Our user id of the test user "ada". Accounts' demo data creates the root account.
    private static readonly Guid Ada = new("a0000000-0000-7000-8000-000000000001");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(user => user.Id == Ada, cancellationToken))
        {
            return;
        }

        var admin = await db.Roles.SingleAsync(role => role.Name == BackofficeRole.Admin, cancellationToken);
        var ada = new BackofficeUser(Ada, "Ada Admin", "ada@example.com");
        ada.SetRoles([admin.Id]);

        db.Users.Add(ada);
        await db.SaveChangesAsync(cancellationToken);
    }
}
