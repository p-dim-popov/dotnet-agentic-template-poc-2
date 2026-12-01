using CatalogInventory.Contracts;
using CatalogInventory.Domain;
using CatalogInventory.Persistence;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;
using Wolverine;

namespace CatalogInventory.Features;

public static class ReceiveStockHandler
{
    public static async Task<Result> Handle(
        ReceiveStock command, CatalogInventoryDbContext db, IMessageBus bus, CancellationToken cancellationToken)
    {
        var item = await db.StockItems
            .SingleOrDefaultAsync(candidate => candidate.ProductId == command.ProductId, cancellationToken);
        if (item is null)
        {
            return InventoryErrors.StockItemNotFound;
        }

        item.Receive(command.Quantity);
        await bus.PublishEventsAsync(item);

        return Result.Success();
    }
}
