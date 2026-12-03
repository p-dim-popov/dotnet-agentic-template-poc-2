using Catalog.Contracts;
using CatalogInventory.Domain;
using CatalogInventory.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CatalogInventory.Features;

/// <summary>A pure event consumer: every new product gets a stock item.</summary>
public static class ProductCreatedHandler
{
    public static async Task Handle(
        ProductCreated @event, CatalogInventoryDbContext db, CancellationToken cancellationToken)
    {
        // The event can arrive twice. The second time the item is already there.
        if (await db.StockItems.AnyAsync(item => item.ProductId == @event.ProductId, cancellationToken))
        {
            return;
        }

        db.StockItems.Add(new StockItem(@event.ProductId));
    }
}
