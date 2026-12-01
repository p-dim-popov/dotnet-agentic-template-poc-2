using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace Hosts.Tests;

/// <summary>
/// Does what a browser does: follows the sign-in redirects to Keycloak, fills in the login form,
/// and sends the antiforgery header on mutating requests. Sign-in is the real OpenID Connect flow.
/// </summary>
public sealed partial class Browser(HttpClient app) : IDisposable
{
    // Keycloak marks its cookies Secure. A browser accepts that on http://localhost, HttpClient's cookie
    // container does not, so the cookies are kept by hand.
    private readonly HttpClient _keycloak = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
    private readonly Dictionary<string, string> _keycloakCookies = [];
    private string? _antiforgeryToken;

    public HttpClient App => app;

    /// <summary>The Set-Cookie headers of the response that completed the last sign-in.</summary>
    public IReadOnlyList<string> SessionCookies { get; private set; } = [];

    /// <summary>Signs in and returns the address that the app sent the browser to afterwards.</summary>
    public async Task<string> SignInAsync(string user, string? returnUrl = null)
    {
        var login = await app.GetAsync(
            returnUrl is null ? "/bff/login" : $"/bff/login?returnUrl={Uri.EscapeDataString(returnUrl)}",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var page = await FollowInsideKeycloakAsync(await KeycloakAsync(HttpMethod.Get, login.Headers.Location!));

        // Keycloak shows its login page the first time. After that its own session answers at once.
        if (page.StatusCode == HttpStatusCode.OK)
        {
            var html = await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            var action = WebUtility.HtmlDecode(LoginFormAction().Match(html).Groups[1].Value);

            page = await FollowInsideKeycloakAsync(await KeycloakAsync(
                HttpMethod.Post,
                new Uri(action),
                new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = user, ["password"] = user })));
        }

        var callback = page.Headers.Location;
        if (callback is null)
        {
            var text = HtmlTag().Replace(await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), " ");
            Assert.Fail($"Keycloak did not send the browser back to the app ({(int)page.StatusCode}): {Whitespace().Replace(text, " ").Trim()}");
        }

        var completed = await app.GetAsync(callback, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Redirect, completed.StatusCode);
        SessionCookies = [.. completed.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : []];

        // The first call after sign-in fetches the user and, with it, the antiforgery token.
        var me = await app.GetAsync("/bff/user", TestContext.Current.CancellationToken);
        me.EnsureSuccessStatusCode();
        _antiforgeryToken = me.Headers.GetValues("Set-Cookie")
            .Select(cookie => AntiforgeryCookie().Match(cookie))
            .First(match => match.Success).Groups[1].Value;

        return completed.Headers.Location!.OriginalString;
    }

    /// <summary>Follows redirects that stay at Keycloak, and stops at a page or at the redirect back to the app.</summary>
    private async Task<HttpResponseMessage> FollowInsideKeycloakAsync(HttpResponseMessage response)
    {
        while (response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther
            && response.Headers.Location is { } next
            && next.Authority == response.RequestMessage!.RequestUri!.Authority)
        {
            response = await KeycloakAsync(HttpMethod.Get, next);
        }

        return response;
    }

    private async Task<HttpResponseMessage> KeycloakAsync(HttpMethod method, Uri address, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, address) { Content = content };
        if (_keycloakCookies.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", _keycloakCookies.Select(cookie => $"{cookie.Key}={cookie.Value}")));
        }

        var response = await _keycloak.SendAsync(request, TestContext.Current.CancellationToken);

        foreach (var cookie in response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [])
        {
            var pair = cookie.Split(';')[0].Split('=', 2);
            if (pair[1].Length == 0)
            {
                _keycloakCookies.Remove(pair[0]);
            }
            else
            {
                _keycloakCookies[pair[0]] = pair[1];
            }
        }

        return response;
    }

    public Task<HttpResponseMessage> GetAsync(string path) => app.GetAsync(path, TestContext.Current.CancellationToken);

    public Task<T?> GetAsync<T>(string path) => app.GetFromJsonAsync<T>(path, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> PostAsync(string path, object? body = null) => SendAsync(HttpMethod.Post, path, body);

    public Task<HttpResponseMessage> PutAsync(string path, object body) => SendAsync(HttpMethod.Put, path, body);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, bool antiforgery = true)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Content = body is null ? null : JsonContent.Create(body);

        if (antiforgery && _antiforgeryToken is not null)
        {
            request.Headers.Add("X-XSRF-TOKEN", _antiforgeryToken);
        }

        return await app.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public void Dispose()
    {
        _keycloak.Dispose();
        app.Dispose();
    }

    [GeneratedRegex("<form[^>]*id=\"kc-form-login\"[^>]*action=\"([^\"]+)\"")]
    private static partial Regex LoginFormAction();

    [GeneratedRegex("<(script|style)[\\s\\S]*?</\\1>|<[^>]+>")]
    private static partial Regex HtmlTag();

    [GeneratedRegex("\\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex("^XSRF-TOKEN=([^;]+)")]
    private static partial Regex AntiforgeryCookie();
}
