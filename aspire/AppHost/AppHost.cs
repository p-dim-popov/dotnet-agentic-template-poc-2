// The one place that describes what runs. `mise run dev` starts this, and this starts everything else.
// The same file produces the Compose files of both deployment stacks.
var builder = DistributedApplication.CreateBuilder(args);

// Which stack to publish: "cloud" (every app, the default) or "selfhosted" (the customer image of one app).
var stack = builder.Configuration["Stack"] ?? "cloud";
var environment = builder.Environment.EnvironmentName;

// The Aspire dashboard is off in a deployed stack, because it would publish a port with no sign-in.
builder.AddDockerComposeEnvironment($"{stack}-stack").WithDashboard(false);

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
    .WithRealmImport("keycloak/app-realm.json")
    .WithEnvironment("BACKOFFICE_CLIENT_SECRET", backofficeSecret)
    .WithEnvironment("STOREFRONT_CLIENT_SECRET", storefrontSecret);

// Demo data in a deployed stack is for trials only. In development the migration worker always writes it.
var demoData = builder.AddParameter("demo-data", "false");

if (builder.ExecutionContext.IsPublishMode)
{
    // A deployed Keycloak keeps its data. In development it starts from the realm file every time, because
    // the realm holds each app's address and Aspire allocates a new port on every start.
    // The reverse proxy in front serves Keycloak on auth.<base domain>. The hosts reach it inside the stack.
    keycloak
        .WithDataVolume($"{stack}-keycloak")
        .WithEnvironment("KC_HOSTNAME", ReferenceExpression.Create($"https://auth.{baseDomain}"))
        .WithEnvironment("KC_HOSTNAME_BACKCHANNEL_DYNAMIC", "true")
        .WithEnvironment("KC_HTTP_ENABLED", "true")
        .WithEnvironment("KC_PROXY_HEADERS", "xforwarded");
}

if (stack == "selfhosted")
{
    // The customer stack: one image that applies its own migrations at startup.
    var storefront = builder
        .AddDotnetProject(
            "storefront", "../../hosts/SelfHosted.Storefront/SelfHosted.Storefront.csproj", options => options.ExcludeLaunchProfile = true)
        .WithReference(database, "Default")
        .WithEnvironment("Identity__Clients__Storefront__ClientSecret", storefrontSecret)
        .WithEnvironment("DemoData", demoData)
        .WaitFor(database)
        .WaitFor(keycloak);

    ConfigureHost(storefront);
    NameFirstAdmin(storefront, "Storefront");
    builder.Build().Run();
    return;
}

// In the cloud stack no host instance migrates. This worker runs once and finishes before any instance starts.
var migrations = builder
    .AddDotnetProject("migrations", "../MigrationWorker/MigrationWorker.csproj", options => options.ExcludeLaunchProfile = true)
    .WithReference(database, "Default")
    .WithEnvironment("DOTNET_ENVIRONMENT", environment)
    .WaitFor(database);

if (builder.ExecutionContext.IsPublishMode)
{
    migrations.WithEnvironment("DemoData", demoData);
}

var cloud = builder
    .AddDotnetProject("cloud", "../../hosts/Cloud/Cloud.csproj", options => options.ExcludeLaunchProfile = true)
    .WithReference(database, "Default")
    .WithEnvironment("Identity__Clients__Backoffice__ClientSecret", backofficeSecret)
    .WithEnvironment("Identity__Clients__Storefront__ClientSecret", storefrontSecret)
    .WaitForCompletion(migrations)
    .WaitFor(keycloak);

ConfigureHost(cloud);
NameFirstAdmin(cloud, "Backoffice");
NameFirstAdmin(cloud, "Storefront");

if (builder.ExecutionContext.IsRunMode)
{
    // Development: each frontend has a dev server, and the host forwards unmatched requests to it.
    // The dev servers carry no proxy configuration. The browser only ever talks to the host.
    // The Blazor dev server runs under dotnet watch, so hot reload works. It also works through the host.
    var backofficeWeb = builder
        .AddExecutable("backoffice-web", "dotnet", "../../web/apps/backoffice", "watch", "--non-interactive", "--no-launch-profile")
        .WithHttpEndpoint()
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", environment)
        .WithEnvironment("DOTNET_WATCH_SUPPRESS_LAUNCH_BROWSER", "1");

    backofficeWeb.WithEnvironment(
        "ASPNETCORE_URLS",
        ReferenceExpression.Create($"http://localhost:{backofficeWeb.GetEndpoint("http").Property(EndpointProperty.TargetPort)}"));

    var storefrontWeb = builder.AddViteApp("storefront-web", "../../web/apps/storefront")
        .WithNpm();

    // The watcher: when backend code changes, it rewrites each app's OpenAPI document and regenerates both
    // API clients. It builds into its own folder, so it never touches the files of the running host.
    builder
        .AddExecutable(
            "api-clients", "dotnet", "../../hosts/Cloud",
            "watch", "--non-interactive", "build", "--artifacts-path", "../../artifacts/api-clients", "--property:RegenerateApiClients=true")
        .WaitFor(cloud);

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
    else
    {
        // Deployed: plain HTTP inside the stack. The reverse proxy in front handles TLS and domains.
        host.WithHttpEndpoint().WithEnvironment("Identity__RequireHttpsMetadata", "false");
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

// The first admin of an app, by email. Whoever deploys sets it. That person receives the admin role when they
// sign in. The parameter exists only in a deployed stack. In development the demo data has an admin, and
// Aspire reports a parameter with an empty value as missing.
void NameFirstAdmin(IResourceBuilder<Aspire.Hosting.Dotnet.DotnetProjectResource> host, string app)
{
    if (builder.ExecutionContext.IsPublishMode)
    {
        host.WithEnvironment($"{app}__FirstAdmin", builder.AddParameter($"{app.ToLowerInvariant()}-first-admin", ""));
    }
}
