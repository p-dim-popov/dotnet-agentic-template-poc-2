using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Persistence;
using StorefrontUsers.Permissions;

namespace Storefront.Features.Orders;

internal sealed class MyOrdersEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/orders", Handle)
        .RequireAuthorization(StorefrontPermissions.OrdersReadOwn);

    private static async Task<Ok<IReadOnlyList<MyOrdersResponse>>> Handle(
        ClaimsPrincipal user, ReadDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(await MyOrdersQuery.RunAsync(db, user.UserId(), cancellationToken));
}
