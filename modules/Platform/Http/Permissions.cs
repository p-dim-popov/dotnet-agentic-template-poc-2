using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Platform.Http;

public static class Permissions
{
    /// <summary>The claim that holds one permission string, such as <c>orders:cancel</c>.</summary>
    public const string ClaimType = "permission";

    /// <summary>Our own user id. Integration.Identity puts it on the principal at sign-in.</summary>
    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The principal has no user id."));

    public static IReadOnlyList<string> PermissionsOf(this ClaimsPrincipal user) =>
        [.. user.FindAll(ClaimType).Select(claim => claim.Value).Order(StringComparer.Ordinal)];
}

/// <summary>
/// Turns <c>RequireAuthorization("orders:cancel")</c> into a policy that requires that permission.
/// A permission is named <c>area:action</c>. No policy is registered by hand.
/// </summary>
internal sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
        await base.GetPolicyAsync(policyName)
        ?? (policyName.Contains(':')
            ? new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireClaim(Permissions.ClaimType, policyName)
                .Build()
            : null);
}
