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

        builder.Services.AddDbContext<TContext>(options => options.UseModuleDatabase(typeof(TContext), connectionString));
        builder.Services.AddSingleton(new ModuleContext(typeof(TContext)));
        builder.Services.TryAddModuleMigrator();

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
            .UseSnakeCaseNamingConvention();

    private static void TryAddModuleMigrator(this IServiceCollection services)
    {
        if (services.All(service => service.ServiceType != typeof(ModuleMigrator)))
        {
            services.AddScoped<ModuleMigrator>();
        }
    }
}

/// <summary>One entry per registered module context.</summary>
public sealed record ModuleContext(Type ContextType);
