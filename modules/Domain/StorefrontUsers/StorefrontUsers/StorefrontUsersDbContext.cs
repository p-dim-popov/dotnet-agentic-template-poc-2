using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace StorefrontUsers;

public sealed class StorefrontUsersDbContext(DbContextOptions<StorefrontUsersDbContext> options) : ModuleDbContext(options)
{
    public DbSet<StorefrontUser> Users => Set<StorefrontUser>();

    public DbSet<StorefrontRole> Roles => Set<StorefrontRole>();

    /// <summary>The admin role is required data, not demo data. It always holds every permission of the app.</summary>
    protected override async Task SeedRequiredDataAsync(CancellationToken cancellationToken)
    {
        var admin = await Roles.SingleOrDefaultAsync(role => role.Name == StorefrontRole.Admin, cancellationToken);
        if (admin is null)
        {
            Roles.Add(new StorefrontRole(StorefrontRole.Admin, StorefrontPermissions.All));
        }
        else
        {
            admin.Permissions = [.. StorefrontPermissions.All.Order(StringComparer.Ordinal)];
        }

        await SaveChangesAsync(cancellationToken);
    }
}
