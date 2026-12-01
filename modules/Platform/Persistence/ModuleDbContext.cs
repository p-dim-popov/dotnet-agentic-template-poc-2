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
}
