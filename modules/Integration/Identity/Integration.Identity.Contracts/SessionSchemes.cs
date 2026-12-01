namespace Integration.Identity.Contracts;

/// <summary>
/// The authentication schemes of one app. Each app has its own cookie, so a cookie from one app is refused by another.
/// </summary>
public sealed record SessionSchemes(string App)
{
    /// <summary>The session cookie. It carries the app's name.</summary>
    public string Cookie => App;

    /// <summary>The OpenID Connect handler that talks to the identity provider.</summary>
    public string OpenIdConnect => $"{App}.oidc";
}
