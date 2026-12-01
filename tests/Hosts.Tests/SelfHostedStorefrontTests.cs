using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Kernel;
using Platform.Persistence;
using SelfHosted.Storefront;

namespace Hosts.Tests;

/// <summary>The customer image: one app, its own database, migrations applied by the host itself.</summary>
public sealed class SelfHostedStorefrontTests(TestEnvironment environment)
{
    private const string Storefront = CloudHostFixture.Storefront;

    [Fact]
    public async Task The_host_migrates_a_fresh_database_at_startup_and_a_customer_can_sign_in()
    {
        await using var host = Start();

        await using (var scope = host.Services.CreateAsyncScope())
        {
            foreach (var context in scope.ServiceProvider.GetRequiredService<ModuleMigrator>().InDependencyOrder())
            {
                Assert.Empty(await context.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
            }
        }

        using var browser = new Browser(host.ClientFor(Storefront));
        await browser.SignInAsync("carol");

        var products = await browser.GetAsync<JsonElement[]>("/api/v1/products");
        Assert.NotEmpty(products!);
    }

    [Fact]
    public async Task A_single_app_host_serves_its_app_on_any_hostname()
    {
        await using var host = Start();

        var endpoints = host.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        Assert.DoesNotContain(endpoints, endpoint => endpoint.Metadata.GetMetadata<IHostMetadata>() is not null);

        // Signed in on one hostname, then the same session on the customer's own domain.
        using var browser = new Browser(host.ClientFor(Storefront));
        await browser.SignInAsync("carol");
        var session = browser.SessionCookies.Single(cookie => cookie.StartsWith("__Host-storefront=", StringComparison.Ordinal));

        using var customerDomain = host.ClientFor("shop.customer.example");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/user");
        request.Headers.Add("Cookie", session.Split(';')[0]);
        var response = await customerDomain.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_image_contains_only_the_app_it_ships_and_every_module_that_app_uses()
    {
        await using var host = Start();
        var catalog = host.Services.GetRequiredService<ModuleCatalog>();

        Assert.Single(catalog.InTier(Tier.Experience));
        Assert.Empty(Commands.WithoutHandler(host.Services));

        // No route of any other app exists in this image.
        var routes = host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText).ToList();
        Assert.Contains("/api/v1/orders", routes);
        Assert.DoesNotContain("/api/v1/users", routes);
    }

    // A customer deployment seeds nothing. The test asks for demo data so that it has a user to sign in with.
    private HostFactory<SelfHostedStorefrontHost> Start() => new(new Dictionary<string, string?>(
        environment.SettingsFor("selfhosted")) { ["DemoData"] = "true" });
}
