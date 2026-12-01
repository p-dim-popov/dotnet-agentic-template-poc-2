using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;

namespace Backoffice.Features.Session;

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

    private static Ok<UserResponse> Handle(ClaimsPrincipal user, HttpContext context)
    {
        context.IssueAntiforgeryToken();

        return TypedResults.Ok(new UserResponse(
            user.UserId(),
            user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            user.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            user.PermissionsOf()));
    }
}
