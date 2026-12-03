using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Platform.Http;

namespace Hosts.Tests;

/// <summary>
/// The cloud host, running. The security defaults are tested here, where a mistake in the wiring shows.
/// </summary>
public sealed class CloudHostTests(CloudHostFixture cloud) : IClassFixture<CloudHostFixture>
{
    private const string Backoffice = CloudHostFixture.Backoffice;
    private const string Storefront = CloudHostFixture.Storefront;

    [Fact]
    public void Every_command_the_apps_can_send_has_a_handler() =>
        Assert.Empty(Commands.WithoutHandler(cloud.Host.Services));

    [Fact]
    public async Task Every_endpoint_is_closed_unless_it_says_it_is_public()
    {
        var endpoints = cloud.Host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>() is not null)
            .ToList();

        Assert.NotEmpty(endpoints);

        foreach (var endpoint in endpoints)
        {
            var host = endpoint.Metadata.GetMetadata<IHostMetadata>()?.Hosts.First() ?? Backoffice;
            var method = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            var path = "/" + string.Join('/', endpoint.RoutePattern.PathSegments.Select(segment =>
                segment.IsSimple && segment.Parts[0] is Microsoft.AspNetCore.Routing.Patterns.RoutePatternLiteralPart literal
                    ? literal.Content
                    : Guid.Empty.ToString()));

            using var anonymous = cloud.Host.ClientFor(host);
            var response = await anonymous.SendAsync(
                new HttpRequestMessage(new HttpMethod(method), path), TestContext.Current.CancellationToken);

            Assert.True(
                response.StatusCode == HttpStatusCode.Unauthorized,
                $"{method} {host}{path} answered {(int)response.StatusCode} to an anonymous caller.");
        }
    }

    [Fact]
    public void Every_api_endpoint_requires_a_permission_and_never_a_role()
    {
        var violations = cloud.Host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith(RouteConventions.Api, StringComparison.Ordinal))
            .Where(endpoint =>
            {
                var rules = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
                return rules.Any(rule => rule.Roles is not null) || !rules.Any(rule => rule.Policy?.Contains(':') == true);
            })
            .Select(endpoint => endpoint.DisplayName);

        Assert.Empty(violations);
    }

    [Fact]
    public async Task The_session_cookie_is_http_only_secure_same_site_and_scoped_to_the_root()
    {
        using var browser = cloud.Browse(Backoffice);

        await browser.SignInAsync("ada");

        var cookie = Assert.Single(browser.SessionCookies, cookie => cookie.StartsWith("__Host-backoffice=", StringComparison.Ordinal));
        var flags = cookie.ToLowerInvariant();
        Assert.Contains("; httponly", flags);
        Assert.Contains("; secure", flags);
        Assert.Contains("; samesite=lax", flags);
        Assert.Contains("; path=/", flags);
        Assert.DoesNotContain("domain=", flags);
    }

    [Fact]
    public async Task The_user_endpoint_returns_the_claims_and_a_flat_permission_list()
    {
        using var browser = cloud.Browse(Backoffice);
        await browser.SignInAsync("ada");

        var user = await browser.GetAsync<JsonElement>("/bff/user");

        Assert.Equal("ada@example.com", user.GetProperty("email").GetString());
        Assert.Contains("orders:ship", user.GetProperty("permissions").EnumerateArray().Select(item => item.GetString()));
    }

    [Theory]
    [InlineData("/orders", "/orders")]
    [InlineData("https://evil.example/steal", "/")]
    [InlineData("//evil.example", "/")]
    public async Task The_return_address_after_sign_in_must_be_a_local_path(string returnUrl, string expected)
    {
        using var browser = cloud.Browse(Backoffice);

        var landedOn = await browser.SignInAsync("ada", returnUrl);

        Assert.Equal(expected, landedOn);
    }

    [Fact]
    public async Task A_mutating_request_without_the_antiforgery_header_is_refused()
    {
        using var browser = cloud.Browse(Backoffice);
        await browser.SignInAsync("ada");
        var role = new { name = $"Role {Guid.CreateVersion7():N}", permissions = Array.Empty<string>() };

        var without = await browser.SendAsync(HttpMethod.Post, "/api/v1/roles", role, antiforgery: false);
        var with = await browser.PostAsync("/api/v1/roles", role);

        Assert.Equal(HttpStatusCode.BadRequest, without.StatusCode);
        Assert.Equal("http.antiforgery_failed", (await Json(without)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.OK, with.StatusCode);
    }

    [Fact]
    public async Task A_cookie_from_one_app_is_refused_by_another()
    {
        using var browser = cloud.Browse(Backoffice);
        await browser.SignInAsync("ada");
        var value = browser.SessionCookies
            .Single(cookie => cookie.StartsWith("__Host-backoffice=", StringComparison.Ordinal))
            .Split(';')[0]["__Host-backoffice=".Length..];

        // The same cookie value, presented to the other app under that app's cookie name.
        using var other = cloud.Host.ClientFor(Storefront);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff/user");
        request.Headers.Add("Cookie", $"__Host-storefront={value}");
        var response = await other.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task One_person_has_unrelated_permissions_in_each_app()
    {
        // Carol is a Storefront customer. In the Backoffice she gets a user record with no role.
        using var backoffice = cloud.Browse(Backoffice);
        await backoffice.SignInAsync("carol");
        using var storefront = cloud.Browse(Storefront);
        await storefront.SignInAsync("carol");

        Assert.Equal(HttpStatusCode.Forbidden, (await backoffice.GetAsync("/api/v1/products")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await storefront.GetAsync("/api/v1/products")).StatusCode);
    }

    [Fact]
    public async Task Both_kinds_of_validation_failure_come_back_in_the_same_form()
    {
        using var browser = cloud.Browse(Backoffice);
        await browser.SignInAsync("ada");

        // A shape rule: an attribute on the request, checked at the endpoint.
        var shape = await browser.PostAsync(
            "/api/v1/products", new { sku = "x", name = "Tea", price = 5m, currency = "EUR" });

        // A business rule: the FluentValidation validator beside the command handler.
        var business = await browser.PostAsync(
            "/api/v1/products", new { sku = $"JPY-{Random.Shared.Next(100000)}", name = "Tea", price = 5m, currency = "JPY" });

        Assert.Equal(HttpStatusCode.BadRequest, shape.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, business.StatusCode);
        Assert.Equal(JsonValueKind.Array, (await Json(shape)).GetProperty("errors").GetProperty("sku").ValueKind);
        Assert.Equal(JsonValueKind.Array, (await Json(business)).GetProperty("errors").GetProperty("currency").ValueKind);
    }

    [Fact]
    public async Task An_expected_failure_is_a_problem_with_a_module_code()
    {
        using var browser = cloud.Browse(Backoffice);
        await browser.SignInAsync("ada");
        var product = new { sku = $"DUP-{Random.Shared.Next(100000)}", name = "Tea", price = 5m, currency = "EUR" };

        await browser.PostAsync("/api/v1/products", product);
        var second = await browser.PostAsync("/api/v1/products", product);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);
        Assert.Equal("catalog.sku_taken", (await Json(second)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_order_flows_from_the_storefront_through_inventory_to_the_backoffice()
    {
        using var backoffice = cloud.Browse(Backoffice);
        await backoffice.SignInAsync("ada");
        using var storefront = cloud.Browse(Storefront);
        await storefront.SignInAsync("carol");

        // Backoffice: a new product, with stock. CatalogInventory creates the stock item from Catalog's event.
        var sku = $"FLOW-{Random.Shared.Next(100000)}";
        var created = await Json(await backoffice.PostAsync(
            "/api/v1/products", new { sku, name = $"Flow tea {sku}", price = 4.5m, currency = "EUR" }));
        var productId = created.GetProperty("id").GetGuid();
        await Eventually(async () =>
            (await backoffice.PostAsync($"/api/v1/products/{productId}/stock-receipts", new { quantity = 3 })).IsSuccessStatusCode);

        // Storefront: the customer orders all of it.
        var placed = await storefront.PostAsync(
            "/api/v1/orders", new { lines = new[] { new { productId, quantity = 3 } } });
        Assert.Equal(HttpStatusCode.OK, placed.StatusCode);
        var orderId = (await Json(placed)).GetProperty("id").GetGuid();

        // Orders -> CatalogInventory -> Orders, through events. Then the Backoffice sees a confirmed order.
        await Eventually(async () =>
            (await backoffice.GetAsync<JsonElement>($"/api/v1/orders/{orderId}")).GetProperty("status").GetString() == "Confirmed");

        var details = await backoffice.GetAsync<JsonElement>($"/api/v1/orders/{orderId}");
        Assert.Equal("Carol Customer", details.GetProperty("customer").GetString());

        // The last unit is reserved, so Catalog took the product off sale.
        await Eventually(async () =>
            (await backoffice.GetAsync<JsonElement[]>("/api/v1/products"))!
                .Single(product => product.GetProperty("id").GetGuid() == productId)
                .GetProperty("isAvailable").GetBoolean() == false);

        Assert.Equal(HttpStatusCode.NoContent, (await backoffice.PostAsync($"/api/v1/orders/{orderId}/ship")).StatusCode);

        // A shipped order cannot be cancelled: the same handler answers both apps.
        var cancel = await storefront.PostAsync($"/api/v1/orders/{orderId}/cancel");
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Equal("orders.already_shipped", (await Json(cancel)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_role_change_applies_on_the_next_request()
    {
        using var admin = cloud.Browse(Backoffice);
        await admin.SignInAsync("ada");
        using var sam = cloud.Browse(Backoffice);
        await sam.SignInAsync("sam");
        Assert.Equal(HttpStatusCode.Forbidden, (await sam.GetAsync("/api/v1/orders")).StatusCode);

        var samId = (await sam.GetAsync<JsonElement>("/bff/user")).GetProperty("userId").GetGuid();
        var role = await Json(await admin.PostAsync(
            "/api/v1/roles", new { name = $"Reader {Guid.CreateVersion7():N}", permissions = new[] { "orders:read" } }));
        var roleId = role.GetProperty("id").GetGuid();

        // Sam's user record was created during his sign-in, so the admin finds it at once.
        var assigned = await admin.PutAsync($"/api/v1/users/{samId}/roles", new { roleIds = new[] { roleId } });
        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sam.GetAsync("/api/v1/orders")).StatusCode);

        await admin.PutAsync($"/api/v1/roles/{roleId}/permissions", new { permissions = Array.Empty<string>() });
        Assert.Equal(HttpStatusCode.Forbidden, (await sam.GetAsync("/api/v1/orders")).StatusCode);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private static async Task Eventually(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Fail("The condition did not become true within 10 seconds.");
    }
}
