using BackofficeUsers.Permissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Platform.Http;
using Platform.Persistence;

namespace Backoffice.Features.Catalog;

internal sealed class ProductListEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/products", Handle)
        .RequireAuthorization(BackofficePermissions.CatalogRead);

    private static async Task<Ok<IReadOnlyList<ProductListResponse>>> Handle(
        ReadDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(await ProductListQuery.RunAsync(db, cancellationToken));
}
