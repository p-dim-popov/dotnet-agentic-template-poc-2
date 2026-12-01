using Integration.Identity.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;

namespace Backoffice.Features.Session;

/// <summary>Starts sign-in at the identity provider. The browser navigates here. It is not an API call.</summary>
internal sealed class LoginEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Bff
        .MapGet("/login", Handle)
        .AllowAnonymous();

    private static ChallengeHttpResult Handle(string? returnUrl) => TypedResults.Challenge(
        new AuthenticationProperties { RedirectUri = LocalPathOrRoot(returnUrl) },
        [new SessionSchemes(BackofficeModule.App).OpenIdConnect]);

    /// <summary>The return address must be a local path. Anything else is dropped.</summary>
    private static string LocalPathOrRoot(string? returnUrl) =>
        returnUrl is ['/', ..] && !returnUrl.StartsWith("//", StringComparison.Ordinal)
        && !returnUrl.StartsWith("/\\", StringComparison.Ordinal)
            ? returnUrl
            : "/";
}
