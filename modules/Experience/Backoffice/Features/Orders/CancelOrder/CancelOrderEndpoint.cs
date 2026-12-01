using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Orders.Contracts;
using Platform.Http;
using Platform.Kernel;
using Wolverine;

namespace Backoffice.Features.Orders;

internal sealed class CancelOrderEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPost("/orders/{orderId:guid}/cancel", Handle)
        .RequireAuthorization(BackofficePermissions.OrdersCancel)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid orderId, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result>(new CancelOrder(orderId), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
