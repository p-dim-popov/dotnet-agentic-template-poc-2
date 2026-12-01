using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Orders.Contracts;
using Platform.Http;
using Platform.Kernel;
using StorefrontUsers.Permissions;
using Wolverine;

namespace Storefront.Features.Orders;

/// <summary>
/// The Backoffice cancels any order. A customer cancels only their own. The difference is an option on the
/// command. The handler exists once.
/// </summary>
internal sealed class CancelMyOrderEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPost("/orders/{orderId:guid}/cancel", Handle)
        .RequireAuthorization(StorefrontPermissions.OrdersCancelOwn)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid orderId, ClaimsPrincipal user, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result>(
            new CancelOrder(orderId, OnlyForCustomerId: user.UserId()), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
