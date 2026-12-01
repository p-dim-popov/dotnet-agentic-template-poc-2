using BackofficeUsers.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace BackofficeUsers.Persistence;

public sealed class BackofficeUsersDbContext(DbContextOptions<BackofficeUsersDbContext> options) : ModuleDbContext(options)
{
    public DbSet<BackofficeUser> Users => Set<BackofficeUser>();

    public DbSet<BackofficeRole> Roles => Set<BackofficeRole>();
}
