using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Platform.Persistence;

/// <summary>
/// The one read-only context for app queries. It sees every public entity of every module in the host,
/// has no migrations and tracks nothing. An isolated module keeps its entities internal, so it is not here.
/// </summary>
public sealed class ReadDbContext(DbContextOptions<ReadDbContext> options, IEnumerable<ModuleContext> modules)
    : DbContext(options)
{
    internal IReadOnlyList<Type> ModuleContextTypes { get; } = [.. modules.Select(module => module.ContextType)];

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var contextType in ModuleContextTypes)
        {
            foreach (var (_, entity) in ModuleMapping.DbSetsOf(contextType).Where(set => set.Entity.IsPublic))
            {
                modelBuilder.Entity(entity);
            }
        }

        ModuleMapping.MapGuests(modelBuilder, hostContextType: null);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw ReadOnly();

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) => throw ReadOnly();

    private static InvalidOperationException ReadOnly() =>
        new("The read context is read-only. Send a command to the module that owns the data.");
}

/// <summary>Two hosts in one process can hold different modules, so the module set is part of the model's cache key.</summary>
internal sealed class ReadModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) => context is ReadDbContext read
        ? (typeof(ReadDbContext), string.Join('|', read.ModuleContextTypes.Select(type => type.FullName)), designTime)
        : (context.GetType(), designTime);
}
