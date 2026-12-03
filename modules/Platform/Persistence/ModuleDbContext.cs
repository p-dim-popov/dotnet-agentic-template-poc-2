using Microsoft.EntityFrameworkCore;

namespace Platform.Persistence;

/// <summary>
/// The base context of a module. It puts the module's tables in the module's schema,
/// applies the configuration classes of the module, and maps every entity of another
/// module as a guest: in the owner's schema and outside this module's migrations.
/// </summary>
public abstract class ModuleDbContext(DbContextOptions options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(ModuleSchema.Of(GetType()));
        ModuleMapping.ApplyConfigurations(modelBuilder, GetType().Assembly, _ => true);
        ModuleMapping.MapGuests(modelBuilder, GetType());
    }

    /// <summary>
    /// Writes the rows that the module needs in every environment, such as a role that must exist.
    /// EF Core calls this each time it applies the module's migrations, inside the migration lock,
    /// so it runs on every deploy and must be safe to run twice.
    /// </summary>
    protected internal virtual Task SeedRequiredDataAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
