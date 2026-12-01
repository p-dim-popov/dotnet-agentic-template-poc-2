using StorefrontUsers.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace StorefrontUsers.Persistence;

public sealed class StorefrontUsersDbContext(DbContextOptions<StorefrontUsersDbContext> options) : ModuleDbContext(options)
{
    public DbSet<StorefrontUser> Users => Set<StorefrontUser>();

    public DbSet<StorefrontRole> Roles => Set<StorefrontRole>();
}
