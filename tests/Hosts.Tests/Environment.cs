using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Hosts.Tests.TestEnvironment))]

// The hosts share one database server and one Keycloak, and the tests follow messages across modules.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Hosts.Tests;

/// <summary>What every host needs around it: PostgreSQL and Keycloak, in containers, as in development.</summary>
public sealed class TestEnvironment : IAsyncLifetime
{
    public const string BaseDomain = "dev.localhost";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    private readonly IContainer _keycloak = new ContainerBuilder("quay.io/keycloak/keycloak:26.8")
        .WithPortBinding(8080, assignRandomHostPort: true)
        .WithResourceMapping(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "app-realm.json")),
            FilePath.Of("/opt/keycloak/data/import/app-realm.json"))
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin")
        .WithEnvironment("BACKOFFICE_URL", $"https://backoffice.{BaseDomain}")
        .WithEnvironment("STOREFRONT_URL", $"https://storefront.{BaseDomain}")
        .WithCommand("start-dev", "--import-realm")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
            request => request.ForPort(8080).ForPath("/realms/app")))
        .Build();

    public string Authority => $"http://localhost:{_keycloak.GetMappedPublicPort(8080)}/realms/app";

    /// <summary>A connection string for one database on the shared server. Each host has its own database.</summary>
    public string ConnectionString(string database) =>
        new Npgsql.NpgsqlConnectionStringBuilder(_postgres.GetConnectionString()) { Database = database }.ToString();

    /// <summary>The settings that the AppHost gives a host in development.</summary>
    public IReadOnlyDictionary<string, string?> SettingsFor(string database) => new Dictionary<string, string?>
    {
        ["ConnectionStrings:Default"] = ConnectionString(database),
        ["Apps:BaseDomain"] = BaseDomain,
        ["Identity:Authority"] = Authority,
        ["Identity:Clients:Backoffice:ClientSecret"] = "dev-secret-backoffice",
        ["Identity:Clients:Storefront:ClientSecret"] = "dev-secret-storefront",
    };

    public async ValueTask InitializeAsync() => await Task.WhenAll(_postgres.StartAsync(), _keycloak.StartAsync());

    public async ValueTask DisposeAsync()
    {
        await _keycloak.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
