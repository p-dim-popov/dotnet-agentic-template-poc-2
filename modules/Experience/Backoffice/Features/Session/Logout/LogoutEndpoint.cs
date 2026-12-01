using Integration.Identity.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;

namespace Backoffice.Features.Session;

/// <summary>Ends the session here and at the identity provider. The frontend posts a form with the antiforgery token.</summary>
internal sealed class LogoutEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Bff
        .MapPost("/logout", Handle)
        .RequireAuthorization();

    private static SignOutHttpResult Handle()
    {
        var schemes = new SessionSchemes(BackofficeModule.App);

        return TypedResults.SignOut(
            new AuthenticationProperties { RedirectUri = "/" }, [schemes.Cookie, schemes.OpenIdConnect]);
    }
}
