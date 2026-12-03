using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Http;

namespace Integration.Identity;

/// <summary>
/// Web sign-in on the server, with ASP.NET Core's own cookie and OpenID Connect handlers.
/// The browser gets an HttpOnly cookie and never holds a token. This is the only code that talks to the identity provider.
/// It stores nothing: the app that the person signs in to supplies our user id, through <see cref="IAppSignIn"/>.
/// </summary>
internal static class SessionSetup
{
    private const string HostSelected = "HostSelected";

    public static void AddAppSessions(this IHostApplicationBuilder builder, IReadOnlyList<string> apps)
    {
        var settings = builder.Configuration.GetSection("Identity");
        var provider = settings["Provider"] ?? "oidc";

        // One policy scheme picks the app's cookie from the hostname of the request.
        var authentication = builder.Services
            .AddAuthentication(HostSelected)
            .AddPolicyScheme(HostSelected, displayName: null, options => options.ForwardDefaultSelector = context =>
                context.RequestServices.GetRequiredService<AppHostnames>().AppOf(context.Request.Host) ?? apps[0]);

        foreach (var app in apps)
        {
            var slug = app.ToLowerInvariant();

            authentication.AddCookie(SessionSchemes.Cookie(app), options =>
            {
                options.Cookie.Name = $"__Host-{slug}";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.Path = "/";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);

                // The frontend calls the API with fetch. It gets a status code, not a redirect to a login page.
                options.Events.OnRedirectToLogin = context => Status(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Status(context.Response, StatusCodes.Status403Forbidden);
            });

            authentication.AddOpenIdConnect(SessionSchemes.OpenIdConnect(app), options =>
            {
                options.Authority = settings["Authority"];
                options.ClientId = settings[$"Clients:{app}:ClientId"] ?? slug;
                options.ClientSecret = settings[$"Clients:{app}:ClientSecret"];

                // A deployed stack may reach the provider over the internal network. It then says so in configuration.
                options.RequireHttpsMetadata = settings.GetValue("RequireHttpsMetadata", !builder.Environment.IsDevelopment());

                options.SignInScheme = SessionSchemes.Cookie(app);
                options.ResponseType = "code";
                options.ResponseMode = "query";
                options.MapInboundClaims = false;
                options.GetClaimsFromUserInfoEndpoint = false;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.Scope.Add("email");

                // Both apps share one process, so each needs its own callback paths.
                options.CallbackPath = $"/signin-oidc/{slug}";
                options.SignedOutCallbackPath = $"/signout-callback-oidc/{slug}";
                options.RemoteSignOutPath = $"/signout-oidc/{slug}";

                // Only the id token is kept, for sign-out at the provider. It stays inside the encrypted cookie.
                options.SaveTokens = true;
                options.Events.OnTokenValidated = context => OnTokenValidated(context, provider, app);
                options.Events.OnTicketReceived = context =>
                {
                    var idToken = context.Properties?.GetTokenValue("id_token");
                    context.Properties?.StoreTokens(
                        idToken is null ? [] : [new AuthenticationToken { Name = "id_token", Value = idToken }]);
                    return Task.CompletedTask;
                };
            });
        }
    }

    /// <summary>
    /// Hands the proven identity to the app, then swaps the provider's claims for our own: our user id, the name
    /// and the email. The app finishes its work here, so every record exists before the session starts.
    /// </summary>
    private static async Task OnTokenValidated(TokenValidatedContext context, string provider, string app)
    {
        var claims = context.Principal!;
        var email = claims.FindFirstValue("email");
        var emailVerified = bool.TryParse(claims.FindFirstValue("email_verified"), out var verified) && verified;
        var name = claims.FindFirstValue("name") ?? claims.FindFirstValue("preferred_username") ?? email;

        var signIn = context.HttpContext.RequestServices.GetRequiredKeyedService<IAppSignIn>(app);
        var userId = await signIn.SignInAsync(
            new ExternalIdentity(provider, claims.FindFirstValue("sub")!, email, emailVerified, name),
            context.HttpContext.RequestAborted);

        var identity = new ClaimsIdentity(context.Scheme.Name, ClaimTypes.Name, roleType: null);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Name, name ?? string.Empty));
        identity.AddClaim(new Claim(ClaimTypes.Email, email ?? string.Empty));

        context.Principal = new ClaimsPrincipal(identity);
    }

    private static Task Status(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
