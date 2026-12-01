using Catalog.Domain;
using CatalogInventory.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Platform.Http;
using Platform.Persistence;
using StorefrontUsers.Permissions;

namespace Storefront.Features.Catalog;

/// <summary>The shop window: what a customer can order now. The whole query fits in the endpoint.</summary>
internal sealed class ProductListEndpoint : IEndpoint
{
    public static RouteHandlerBuilder Map(AppRoutes routes) => routes.Api
        .MapGet("/products", Handle)
        .RequireAuthorization(StorefrontPermissions.CatalogBrowse);

    private static async Task<Ok<IReadOnlyList<ProductListResponse>>> Handle(
        ReadDbContext db, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProductListResponse> products = await (
                from product in db.Set<Product>()
                join stock in db.Set<StockItem>() on product.Id equals stock.ProductId
                where product.IsAvailable
                orderby product.Name
                select new ProductListResponse(
                    product.Id,
                    product.Name,
                    product.Price.Amount,
                    product.Price.Currency.Code,
                    stock.OnHand - stock.Reserved))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(products);
    }
}
