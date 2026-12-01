using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Platform.Persistence;

/// <summary>
/// Applies the migrations of every module in dependency order: an owner before its guests' hosts.
/// </summary>
public sealed class ModuleMigrator(
    IServiceProvider services,
    IEnumerable<ModuleContext> contexts,
    IEnumerable<IStoreMigration> stores,
    IEnumerable<IDemoData> demoData,
    ILogger<ModuleMigrator> logger)
{
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        foreach (var context in InDependencyOrder())
        {
            logger.LogInformation("Applying migrations of {Context}", context.GetType().Name);
            await context.Database.MigrateAsync(cancellationToken);
        }

        foreach (var store in stores)
        {
            logger.LogInformation("Applying {Store}", store.GetType().Name);
            await store.MigrateAsync(cancellationToken);
        }
    }

    /// <summary>Writes the demo data of every module, owners first.</summary>
    public async Task SeedDemoDataAsync(CancellationToken cancellationToken = default)
    {
        var order = InDependencyOrder().Select(context => ModuleSchema.Of(context.GetType())).ToList();

        foreach (var seeder in demoData.OrderBy(seeder => order.IndexOf(ModuleSchema.Of(seeder.GetType().Assembly))))
        {
            logger.LogInformation("Seeding {DemoData}", seeder.GetType().Name);
            await seeder.SeedAsync(cancellationToken);
        }
    }

    public IReadOnlyList<DbContext> InDependencyOrder()
    {
        var bySchema = contexts
            .Select(entry => (DbContext)services.GetRequiredService(entry.ContextType))
            .ToDictionary(context => ModuleSchema.Of(context.GetType()));

        var ordered = new List<DbContext>();
        var visiting = new HashSet<string>();

        foreach (var schema in bySchema.Keys.Order(StringComparer.Ordinal))
        {
            Visit(schema);
        }

        return ordered;

        void Visit(string schema)
        {
            var context = bySchema[schema];
            if (ordered.Contains(context))
            {
                return;
            }

            if (!visiting.Add(schema))
            {
                throw new InvalidOperationException($"Module data links form a cycle at schema '{schema}'.");
            }

            // A guest is an entity mapped to another module's schema.
            var owners = context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
                .Select(entityType => entityType.GetSchema())
                .Where(owner => owner is not null && owner != schema && bySchema.ContainsKey(owner))
                .Distinct()
                .Order(StringComparer.Ordinal);

            foreach (var owner in owners)
            {
                Visit(owner!);
            }

            ordered.Add(context);
        }
    }
}
