using Cloud;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

namespace Hosts.Tests;

/// <summary>The cloud host with every app, after the migration step that runs once per deploy.</summary>
public sealed class CloudHostFixture(TestEnvironment environment) : IAsyncLifetime
{
    public const string Backoffice = $"backoffice.{TestEnvironment.BaseDomain}";
    public const string Storefront = $"storefront.{TestEnvironment.BaseDomain}";

    private HostFactory<CloudHost>? _factory;

    public HostFactory<CloudHost> Host => _factory!;

    public Browser Browse(string host) => new(Host.ClientFor(host));

    public async ValueTask InitializeAsync()
    {
        var settings = environment.SettingsFor("cloud");

        // In the cloud no instance migrates. The worker does, before any instance starts. This is the worker's code.
        var worker = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder();
        worker.Configuration.AddInMemoryCollection(settings);
        worker.AddModules(typeof(CloudHost).Assembly);
        using (var built = worker.Build())
        {
            await using var scope = built.Services.CreateAsyncScope();
            var migrator = scope.ServiceProvider.GetRequiredService<ModuleMigrator>();
            await migrator.MigrateAsync();
            await migrator.SeedDemoDataAsync();
        }

        _factory = new HostFactory<CloudHost>(settings);
        _ = _factory.Services;
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }
}
