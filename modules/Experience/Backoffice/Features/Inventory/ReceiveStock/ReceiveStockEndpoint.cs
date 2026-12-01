using BackofficeUsers.Permissions;
using CatalogInventory.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Kernel;
using Wolverine;

namespace Backoffice.Features.Inventory;

internal sealed class ReceiveStockEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPost("/products/{productId:guid}/stock-receipts", Handle)
        .RequireAuthorization(BackofficePermissions.InventoryReceive)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid productId, ReceiveStockRequest request, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result>(new ReceiveStock(productId, request.Quantity), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
