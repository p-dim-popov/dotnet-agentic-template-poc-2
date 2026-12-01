using BackofficeUsers.Contracts;
using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Kernel;
using Wolverine;

namespace Backoffice.Features.Users;

internal sealed class SetRolePermissionsEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPut("/roles/{roleId:guid}/permissions", Handle)
        .RequireAuthorization(BackofficePermissions.UsersManage)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid roleId, SetRolePermissionsRequest request, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result>(
            new SetBackofficeRolePermissions(roleId, request.Permissions), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
