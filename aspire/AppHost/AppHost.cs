// The one place that describes what runs. `mise run dev` starts this, and this starts everything else.
// The same file produces the Compose files of both deployment stacks.
var builder = DistributedApplication.CreateBuilder(args);

// Which stack to publish: "cloud" (every app, the default) or "selfhosted" (the customer image of one app).
var stack = builder.Configuration["Stack"] ?? "cloud";
var environment = builder.Environment.EnvironmentName;

builder.AddDockerComposeEnvironment(stack).WithDashboard(false);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("18")
    .WithDataVolume($"{stack}-postgres");
var database = postgres.AddDatabase("appdb", "app");

var backofficeSecret = builder.AddParameter("backoffice-client-secret", "dev-secret-backoffice", secret: true);
var storefrontSecret = builder.AddParameter("storefront-client-secret", "dev-secret-storefront", secret: true);

// The base domain of the app hostnames. Each app answers on <app>.<base domain>.
var baseDomain = builder.AddParameter("base-domain", "dev.localhost");

var keycloak = builder.AddKeycloak("keycloak")
    .WithImageTag("26.8")
    .WithDataVolume($"{stack}-keycloak")
    .WithRealmImport("keycloak/app-realm.json")
    .WithEnvironment("BACKOFFICE_CLIENT_SECRET", backofficeSecret)
    .WithEnvironment("STOREFRONT_CLIENT_SECRET", storefrontSecret);

if (stack == "selfhosted")
{
    // The customer stack: one image that applies its own migrations at startup.
    var storefront = builder
        .AddDotnetProject(
            "storefront", "../../hosts/SelfHosted.Storefront/SelfHosted.Storefront.csproj", options => options.ExcludeLaunchProfile = true)
        .WithReference(database, "Default")
        .WithEnvironment("Identity__Clients__Storefront__ClientSecret", storefrontSecret)
        .WaitFor(database)
        .WaitFor(keycloak);

    ConfigureHost(storefront);
    builder.Build().Run();
    return;
}

// In the cloud stack no host instance migrates. This worker runs once and finishes before any instance starts.
var migrations = builder
    .AddDotnetProject("migrations", "../MigrationWorker/MigrationWorker.csproj", options => options.ExcludeLaunchProfile = true)
    .WithReference(database, "Default")
    .WithEnvironment("DOTNET_ENVIRONMENT", environment)
    .WaitFor(database);

var cloud = builder
    .AddDotnetProject("cloud", "../../hosts/Cloud/Cloud.csproj", options => options.ExcludeLaunchProfile = true)
    .WithReference(database, "Default")
    .WithEnvironment("Identity__Clients__Backoffice__ClientSecret", backofficeSecret)
    .WithEnvironment("Identity__Clients__Storefront__ClientSecret", storefrontSecret)
    .WaitForCompletion(migrations)
    .WaitFor(keycloak);

ConfigureHost(cloud);

if (builder.ExecutionContext.IsRunMode)
{
    // Development: each frontend has a dev server, and the host forwards unmatched requests to it.
    // The dev servers carry no proxy configuration. The browser only ever talks to the host.
    var backofficeWeb = builder
        .AddDotnetProject(
            "backoffice-web", "../../web/apps/backoffice/Backoffice.Web.csproj", options => options.ExcludeLaunchProfile = true)
        .WithHttpEndpoint()
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", environment);

    var storefrontWeb = builder.AddViteApp("storefront-web", "../../web/apps/storefront")
        .WithNpm();

    cloud
        .WithEnvironment("Apps__DevServers__Backoffice", backofficeWeb.GetEndpoint("http"))
        .WithEnvironment("Apps__DevServers__Storefront", storefrontWeb.GetEndpoint("http"))
        .WaitFor(backofficeWeb)
        .WaitFor(storefrontWeb);
}

builder.Build().Run();

// What every host needs: its environment name, the identity provider, and its public addresses in Keycloak.
void ConfigureHost(IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> host)
{
    host.WithEnvironment("ASPNETCORE_ENVIRONMENT", environment)
        .WithEnvironment("Apps__BaseDomain", baseDomain)
        .WithEnvironment("Identity__Authority", ReferenceExpression.Create($"{keycloak.GetEndpoint("http")}/realms/app"));

    if (builder.ExecutionContext.IsRunMode)
    {
        host.WithHttpsEndpoint();
    }

    foreach (var app in new[] { "backoffice", "storefront" })
    {
        // Development: Aspire allocates the port, and Keycloak learns each app's address from it.
        // Deployment: a reverse proxy in front handles TLS, so the address has no port.
        var address = builder.ExecutionContext.IsRunMode
            ? ReferenceExpression.Create($"https://{app}.{baseDomain}:{host.GetEndpoint("https").Property(EndpointProperty.Port)}")
            : ReferenceExpression.Create($"https://{app}.{baseDomain}");

        keycloak.WithEnvironment($"{app.ToUpperInvariant()}_URL", address);
        host.WithUrl(address);
    }
}
