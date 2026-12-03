using Backoffice.Permissions;
using Integration.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Http;
using Platform.Kernel;

[assembly: ModuleTier(Tier.Experience)]

namespace Backoffice;

internal sealed class BackofficeModule : IModule
{
    /// <summary>The app's name. It is also the name of its cookie scheme and the first label of its hostname.</summary>
    public const string App = nameof(Backoffice);

    public void Register(IHostApplicationBuilder builder)
    {
        // Shape rules sit on the requests as attributes. ASP.NET Core checks them at the endpoint.
        builder.Services.AddValidation();

        // Permissions are resolved from the user's roles on each request, so a role change applies at once.
        builder.Services.Configure<CookieAuthenticationOptions>(
            SessionSchemes.Cookie(App), options => options.Events.OnValidatePrincipal = PermissionLoader.LoadAsync);

        // The app's part of sign-in. It runs before the session starts.
        builder.Services.AddKeyedScoped<IAppSignIn, BackofficeSignIn>(App);
    }

    public void MapEndpoints(IEndpointRouteBuilder app) => app.MapEndpoints(typeof(BackofficeModule).Assembly);
}
