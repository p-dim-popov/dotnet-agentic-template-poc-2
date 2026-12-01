using BackofficeUsers.Permissions;
using Catalog.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Kernel;
using Platform.Money;
using Wolverine;

namespace Backoffice.Features.Catalog;

internal sealed class ChangeProductPriceEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPut("/products/{productId:guid}/price", Handle)
        .RequireAuthorization(BackofficePermissions.CatalogManage)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid productId, ChangeProductPriceRequest request, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = new ChangeProductPrice(productId, new Money(request.Price, new Currency(request.Currency)));

        var result = await bus.InvokeAsync<Result>(command, cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
