using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;

namespace Platform.Persistence;

public static class PersistenceExtensions
{
    public const string DefaultConnectionName = "Default";

    /// <summary>Registers a module's context. The module calls this once, from its <c>Register</c> method.</summary>
    public static IHostApplicationBuilder AddModuleDbContext<TContext>(this IHostApplicationBuilder builder)
        where TContext : ModuleDbContext
    {
        var connectionString = builder.Configuration.ModuleConnectionString(typeof(TContext));

        // Wolverine reads the options often, so they are a singleton.
        builder.Services.AddDbContext<TContext>(
            options => options.UseModuleDatabase(typeof(TContext), connectionString),
            optionsLifetime: ServiceLifetime.Singleton);
        builder.Services.AddSingleton(new ModuleContext(typeof(TContext)));

        return builder;
    }

    /// <summary>Registers demo data that the migration worker writes in development.</summary>
    public static IHostApplicationBuilder AddDemoData<TDemoData>(this IHostApplicationBuilder builder)
        where TDemoData : class, IDemoData
    {
        builder.Services.AddScoped<IDemoData, TDemoData>();
        return builder;
    }

    /// <summary>A module resolves its connection by its own name and falls back to the host's default.</summary>
    public static string? ModuleConnectionString(this IConfiguration configuration, Type contextType) =>
        configuration.GetConnectionString(ModuleName.ShortOf(contextType.Assembly))
        ?? configuration.GetConnectionString(DefaultConnectionName);

    public static DbContextOptionsBuilder UseModuleDatabase(
        this DbContextOptionsBuilder options, Type contextType, string? connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable(ModuleSchema.HistoryTable, ModuleSchema.Of(contextType)))
            .UseSnakeCaseNamingConvention()
            // Migrations are only ever applied with MigrateAsync, so there is no synchronous twin.
            .UseAsyncSeeding((context, _, cancellationToken) =>
                ((ModuleDbContext)context).SeedRequiredDataAsync(cancellationToken));
}

/// <summary>One entry per registered module context.</summary>
public sealed record ModuleContext(Type ContextType);

public static class HostMigrationExtensions
{
    /// <summary>
    /// Applies every module's migrations in this host. Only a self-hosted host calls this at startup.
    /// EF Core's migration lock makes the first replica migrate while the others wait.
    /// </summary>
    public static async Task MigrateModulesAsync(this IHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var migrator = scope.ServiceProvider.GetRequiredService<ModuleMigrator>();
        await migrator.MigrateAsync();

        if (scope.ServiceProvider.GetRequiredService<IConfiguration>().GetValue("DemoData", false))
        {
            await migrator.SeedDemoDataAsync();
        }
    }
}
