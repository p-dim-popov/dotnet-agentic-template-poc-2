using BackofficeUsers.Contracts;
using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Kernel;
using Wolverine;

namespace Backoffice.Features.Users;

internal sealed class CreateRoleEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPost("/roles", Handle)
        .RequireAuthorization(BackofficePermissions.UsersManage)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<CreateRoleResponse>, ProblemHttpResult>> Handle(
        CreateRoleRequest request, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<Guid>>(
            new CreateBackofficeRole(request.Name, request.Permissions), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(new CreateRoleResponse(result.Value)) : result.Error.ToProblem();
    }
}
