using Microsoft.AspNetCore.Components;

namespace Backoffice.Web.Features.Auth;

/// <summary>
/// Sign-in and sign-out are browser navigations to the backend, not API calls.
/// These two paths are the only URLs written in app code.
/// </summary>
internal static class AuthNavigation
{
    public const string LoginPath = "/bff/login";
    public const string LogoutPath = "/bff/logout";

    /// <summary>The name of the form field the backend reads the antiforgery token from on sign-out.</summary>
    public const string LogoutTokenField = "__RequestVerificationToken";

    /// <summary>Leaves the app for the identity provider. Sign-in returns to the page the user was on.</summary>
    public static void SignIn(NavigationManager navigation)
    {
        var returnUrl = "/" + navigation.ToBaseRelativePath(navigation.Uri);
        navigation.NavigateTo($"{LoginPath}?returnUrl={Uri.EscapeDataString(returnUrl)}", forceLoad: true);
    }
}
