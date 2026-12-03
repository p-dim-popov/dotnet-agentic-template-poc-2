using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace Accounts;

public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
    : ModuleDbContext(options), IDataProtectionKeyContext
{
    public DbSet<Account> Accounts => Set<Account>();

    /// <summary>The keys that protect the session cookies. In the database, so sessions survive a restart and work on any instance.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
}
