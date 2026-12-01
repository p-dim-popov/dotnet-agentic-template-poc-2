using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Persistence;

namespace Backoffice.Features.Orders;

internal sealed class OrderListEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/orders", Handle)
        .RequireAuthorization(BackofficePermissions.OrdersRead);

    private static async Task<Ok<IReadOnlyList<OrderListResponse>>> Handle(
        ReadDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(await OrderListQuery.RunAsync(db, cancellationToken));
}
