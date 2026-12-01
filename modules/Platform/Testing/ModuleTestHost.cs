using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;
using Testcontainers.PostgreSql;
using Wolverine;
using Xunit;

namespace Platform.Testing;

/// <summary>
/// Runs the module under test, and the modules it references, against PostgreSQL in a container.
/// A test project derives one class from this and registers it as its assembly fixture.
/// </summary>
public abstract class ModuleTestHost : IAsyncLifetime
{
    /// <summary>The same major version as development.</summary>
    public const string PostgresImage = "postgres:18";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder(PostgresImage).Build();
    private IHost? _host;

    /// <summary>The running host. Use Wolverine's tracked sessions on it: <c>Host.InvokeMessageAndWaitAsync(...)</c>.</summary>
    public IHost Host => _host!;

    public IServiceProvider Services => _host!.Services;

    public string ConnectionString => _postgres.GetConnectionString();

    /// <summary>The test assembly. Its references decide which modules run.</summary>
    protected abstract Assembly TestAssembly { get; }

    protected virtual void Configure(IHostApplicationBuilder builder)
    {
    }

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        var builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"ConnectionStrings:{PersistenceExtensions.DefaultConnectionName}"] = ConnectionString,
        });

        builder.AddModules(TestAssembly);

        // One node, so no leader election: the host starts faster.
        builder.Services.UseWolverineSoloMode();

        Configure(builder);
        _host = builder.Build();

        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ModuleMigrator>().MigrateAsync();
        }

        await _host.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        await _postgres.DisposeAsync();
    }

    /// <summary>Runs one unit of work in its own scope, as a request would.</summary>
    public async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    public async Task InScope(Func<IServiceProvider, Task> work)
    {
        await using var scope = Services.CreateAsyncScope();
        await work(scope.ServiceProvider);
    }
}
