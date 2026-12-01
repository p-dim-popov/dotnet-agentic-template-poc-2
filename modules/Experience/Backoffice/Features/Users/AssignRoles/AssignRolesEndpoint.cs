using BackofficeUsers.Contracts;
using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Kernel;
using Wolverine;

namespace Backoffice.Features.Users;

internal sealed class AssignRolesEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPut("/users/{userId:guid}/roles", Handle)
        .RequireAuthorization(BackofficePermissions.UsersManage)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        Guid userId, AssignRolesRequest request, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result>(new AssignBackofficeRoles(userId, request.RoleIds), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
