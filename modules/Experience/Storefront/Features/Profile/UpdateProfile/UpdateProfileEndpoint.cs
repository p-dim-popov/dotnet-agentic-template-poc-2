using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Kernel;
using StorefrontUsers.Contracts;
using StorefrontUsers.Permissions;
using Wolverine;

namespace Storefront.Features.Profile;

internal sealed class UpdateProfileEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapPut("/profile", Handle)
        .RequireAuthorization(StorefrontPermissions.ProfileEdit)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<NoContent, ProblemHttpResult>> Handle(
        UpdateProfileRequest request, ClaimsPrincipal user, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result>(
            new UpdateStorefrontProfile(user.UserId(), request.DisplayName), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
