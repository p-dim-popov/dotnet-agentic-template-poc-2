using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Platform.Http;
using Platform.Persistence;
using StorefrontUsers.Domain;

namespace Storefront.Features.Session;

/// <summary>
/// Who is signed in and what they may do. The frontend uses the permission strings to hide controls.
/// The backend does the enforcing. The call also hands out the antiforgery token.
/// </summary>
internal sealed class UserEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Bff
        .MapGet("/user", Handle)
        .RequireAuthorization()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Ok<UserResponse>> Handle(
        ClaimsPrincipal user, HttpContext context, ReadDbContext db, CancellationToken cancellationToken)
    {
        context.IssueAntiforgeryToken();

        // The customer can change their name in the shop, so it comes from the users module, not from the cookie.
        var userId = user.UserId();
        var displayName = await db.Set<StorefrontUser>()
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => candidate.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);

        return TypedResults.Ok(new UserResponse(
            userId,
            displayName ?? user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            user.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            user.PermissionsOf()));
    }
}
