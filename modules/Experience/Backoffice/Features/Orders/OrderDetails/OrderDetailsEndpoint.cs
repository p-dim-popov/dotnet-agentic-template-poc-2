using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Persistence;

namespace Backoffice.Features.Orders;

internal sealed class OrderDetailsEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/orders/{orderId:guid}", Handle)
        .RequireAuthorization(BackofficePermissions.OrdersRead);

    private static async Task<Results<Ok<OrderDetailsResponse>, NotFound>> Handle(
        Guid orderId, ReadDbContext db, CancellationToken cancellationToken) =>
        await OrderDetailsQuery.RunAsync(db, orderId, cancellationToken) is { } order
            ? TypedResults.Ok(order)
            : TypedResults.NotFound();
}
