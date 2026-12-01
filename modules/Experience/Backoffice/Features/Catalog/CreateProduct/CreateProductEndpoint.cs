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

/// <summary>The endpoint for a command: it checks who may call, sends the command and shapes the reply.</summary>
internal sealed class CreateProductEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPost("/products", Handle)
        .RequireAuthorization(BackofficePermissions.CatalogManage)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<CreateProductResponse>, ProblemHttpResult>> Handle(
        CreateProductRequest request, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = new CreateProduct(
            request.Sku, request.Name, new Money(request.Price, new Currency(request.Currency)));

        var result = await bus.InvokeAsync<Result<Guid>>(command, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new CreateProductResponse(result.Value))
            : result.Error.ToProblem();
    }
}
