using CatalogInventory.Contracts;

namespace Catalog;

public static class StockReplenishedHandler
{
    public static async Task Handle(StockReplenished @event, CatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([@event.ProductId], cancellationToken);
        product?.IsAvailable = true;
    }
}
