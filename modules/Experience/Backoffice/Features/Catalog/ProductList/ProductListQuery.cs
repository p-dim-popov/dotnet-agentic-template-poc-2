using Catalog.Domain;
using CatalogInventory.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace Backoffice.Features.Catalog;

/// <summary>API composition: one query for one screen, joining Catalog and CatalogInventory.</summary>
internal static class ProductListQuery
{
    public static async Task<IReadOnlyList<ProductListResponse>> RunAsync(
        ReadDbContext db, CancellationToken cancellationToken) => await (
            from product in db.Set<Product>()
            join stock in db.Set<StockItem>() on product.Id equals stock.ProductId into stocks
            from stock in stocks.DefaultIfEmpty()
            orderby product.Name
            select new ProductListResponse(
                product.Id,
                product.Sku,
                product.Name,
                product.Price.Amount,
                product.Price.Currency.Code,
                product.IsAvailable,
                stock == null ? 0 : stock.OnHand,
                stock == null ? 0 : stock.Reserved))
        .ToListAsync(cancellationToken);
}
