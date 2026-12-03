using Microsoft.Extensions.Configuration;

namespace BackofficeUsers;

/// <summary>
/// The first admin is named in settings: whoever deploys sets that person's email in <c>Backoffice__FirstAdmin</c>.
/// When that person signs in, they receive the admin role. After that, admins grant roles inside the app.
/// </summary>
internal static class FirstAdmin
{
    public const string Setting = "Backoffice:FirstAdmin";

    /// <summary>Only an address that the identity provider calls proven counts. Anyone can type an address.</summary>
    public static bool Is(IConfiguration configuration, string? email, bool emailVerified) =>
        emailVerified
        && configuration[Setting] is { Length: > 0 } firstAdmin
        && string.Equals(firstAdmin.Trim(), email, StringComparison.OrdinalIgnoreCase);
}
