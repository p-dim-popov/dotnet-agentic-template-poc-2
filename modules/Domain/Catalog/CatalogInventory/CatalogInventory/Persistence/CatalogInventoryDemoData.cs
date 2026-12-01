using Catalog.Domain;
using CatalogInventory.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace CatalogInventory.Persistence;

internal sealed class CatalogInventoryDemoData(CatalogInventoryDbContext db) : IDemoData
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.StockItems.AnyAsync(cancellationToken))
        {
            return;
        }

        // Reads the guest entity. It cannot write it.
        var productIds = await db.Set<Product>().Select(product => product.Id).ToListAsync(cancellationToken);

        foreach (var productId in productIds)
        {
            var item = new StockItem(productId);
            item.Receive(25);
            db.StockItems.Add(item);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
