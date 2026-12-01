using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Persistence;

namespace Backoffice.Features.Users;

internal sealed class UserListEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/users", Handle)
        .RequireAuthorization(BackofficePermissions.UsersRead);

    private static async Task<Ok<IReadOnlyList<UserListResponse>>> Handle(
        ReadDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(await UserListQuery.RunAsync(db, cancellationToken));
}
