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

internal sealed class PlaceOrderEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPost("/orders", Handle)
        .RequireAuthorization(StorefrontPermissions.OrdersPlace)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<Results<Ok<PlaceOrderResponse>, ProblemHttpResult>> Handle(
        PlaceOrderRequest request, ClaimsPrincipal user, IMessageBus bus, CancellationToken cancellationToken)
    {
        // The customer is always the caller. The request cannot name someone else.
        var command = new PlaceOrder(
            user.UserId(), [.. request.Lines.Select(line => new PlaceOrderLine(line.ProductId, line.Quantity))]);

        var result = await bus.InvokeAsync<Result<Guid>>(command, cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(new PlaceOrderResponse(result.Value)) : result.Error.ToProblem();
    }
}
