using System.Security.Claims;
using StorefrontUsers.Domain;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Persistence;

namespace Storefront.Permissions;

/// <summary>Adds the user's permissions to the principal. The cookie itself never stores them.</summary>
internal static class PermissionLoader
{
    public static async Task LoadAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity)
        {
            return;
        }

        var userId = Platform.Http.Permissions.UserId(context.Principal);
        var db = context.HttpContext.RequestServices.GetRequiredService<ReadDbContext>();

        var roles = await db.Set<StorefrontUser>()
            .Where(user => user.Id == userId)
            .SelectMany(user => user.Roles)
            .Select(assignment => assignment.Role.Permissions)
            .ToListAsync(context.HttpContext.RequestAborted);

        identity.AddClaims(roles
            .SelectMany(permissions => permissions)
            .Distinct()
            .Select(permission => new Claim(Platform.Http.Permissions.ClaimType, permission)));
    }
}
