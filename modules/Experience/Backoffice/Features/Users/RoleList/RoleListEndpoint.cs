using BackofficeUsers.Domain;
using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Platform.Http;
using Platform.Persistence;

namespace Backoffice.Features.Users;

/// <summary>The roles, and the permissions that a role can hold. A query this small needs no query class.</summary>
internal sealed class RoleListEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/roles", Handle)
        .RequireAuthorization(BackofficePermissions.UsersRead);

    private static async Task<Ok<RoleListResponse>> Handle(ReadDbContext db, CancellationToken cancellationToken)
    {
        var roles = await db.Set<BackofficeRole>()
            .OrderBy(role => role.Name)
            .Select(role => new RoleListItem(role.Id, role.Name, role.Permissions))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new RoleListResponse(roles, BackofficePermissions.All));
    }
}
