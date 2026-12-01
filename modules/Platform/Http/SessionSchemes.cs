namespace Platform.Http;

/// <summary>
/// The authentication schemes of one app, named after the app.
/// Each app has its own cookie scheme, so a cookie from one app is refused by another.
/// </summary>
public static class SessionSchemes
{
    /// <summary>The session cookie of the app.</summary>
    public static string Cookie(string app) => app;

    /// <summary>The OpenID Connect handler that sends the app's users to the identity provider.</summary>
    public static string OpenIdConnect(string app) => $"{app}.oidc";
}
