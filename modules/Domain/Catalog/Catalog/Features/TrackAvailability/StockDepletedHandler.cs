using Catalog.Persistence;
using CatalogInventory.Contracts;

namespace Catalog.Features;

/// <summary>The core module reacts to its sibling's event. It never references the sibling's code.</summary>
public static class StockDepletedHandler
{
    public static async Task Handle(StockDepleted @event, CatalogDbContext db, CancellationToken cancellationToken)
    {
        var product = await db.Products.FindAsync([@event.ProductId], cancellationToken);

        // Setting the same value twice changes nothing, so a redelivered event is harmless.
        product?.IsAvailable = false;
    }
}
