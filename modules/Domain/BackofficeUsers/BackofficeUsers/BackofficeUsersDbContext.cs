using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace BackofficeUsers;

public sealed class BackofficeUsersDbContext(DbContextOptions<BackofficeUsersDbContext> options) : ModuleDbContext(options)
{
    public DbSet<BackofficeUser> Users => Set<BackofficeUser>();

    public DbSet<BackofficeRole> Roles => Set<BackofficeRole>();

    /// <summary>The admin role is required data, not demo data. It always holds every permission of the app.</summary>
    protected override async Task SeedRequiredDataAsync(CancellationToken cancellationToken)
    {
        var admin = await Roles.SingleOrDefaultAsync(role => role.Name == BackofficeRole.Admin, cancellationToken);
        if (admin is null)
        {
            Roles.Add(new BackofficeRole(BackofficeRole.Admin, BackofficePermissions.All));
        }
        else
        {
            admin.Permissions = [.. BackofficePermissions.All.Order(StringComparer.Ordinal)];
        }

        await SaveChangesAsync(cancellationToken);
    }
}
