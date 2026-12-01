using Microsoft.JSInterop;

namespace Backoffice.Web.Api;

/// <summary>
/// Reads the antiforgery request token. The backend sets it in the script-readable cookie
/// <c>XSRF-TOKEN</c> each time the app asks who the user is.
/// </summary>
internal sealed class AntiforgeryCookie(IJSRuntime js)
{
    private const string CookieName = "XSRF-TOKEN";

    /// <summary>Returns the token, or null when the cookie is not there.</summary>
    public async ValueTask<string?> ReadAsync(CancellationToken cancellationToken = default)
    {
        string cookies;
        try
        {
            cookies = await js.GetValueAsync<string>("document.cookie", cancellationToken);
        }
        catch (JSException)
        {
            // Without the token the request goes out as it is, and the backend refuses it.
            return null;
        }

        foreach (var cookie in cookies.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = cookie.IndexOf('=');
            if (separator > 0 && cookie.AsSpan(0, separator).SequenceEqual(CookieName))
            {
                return Uri.UnescapeDataString(cookie[(separator + 1)..]);
            }
        }

        return null;
    }
}
