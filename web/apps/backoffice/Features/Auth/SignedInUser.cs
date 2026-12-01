using Backoffice.Web.Client.Models;

namespace Backoffice.Web.Features.Auth;

/// <summary>
/// The signed-in user. Every component under the router receives it as a cascading parameter.
/// </summary>
public sealed record SignedInUser(Guid Id, string Name, string Email, IReadOnlySet<string> Permissions)
{
    public bool Can(string permission) => Permissions.Contains(permission);

    public static SignedInUser From(UserResponse user) => new(
        user.UserId ?? Guid.Empty,
        user.Name ?? "",
        user.Email ?? "",
        new HashSet<string>(user.Permissions ?? [], StringComparer.Ordinal));
}
