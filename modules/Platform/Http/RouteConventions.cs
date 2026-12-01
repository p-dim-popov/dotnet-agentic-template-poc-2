namespace Platform.Http;

/// <summary>The URL prefixes. No other code knows them: an endpoint maps a relative path on a group.</summary>
public static class RouteConventions
{
    /// <summary>The app's API. The version is in the URL from day one.</summary>
    public const string Api = "/api/v1";

    /// <summary>The sign-in endpoints of the app's backend for frontend.</summary>
    public const string Bff = "/bff";
}
