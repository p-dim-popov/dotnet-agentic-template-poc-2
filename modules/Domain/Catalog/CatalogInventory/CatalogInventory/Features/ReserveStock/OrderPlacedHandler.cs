using CatalogInventory.Contracts;
using CatalogInventory.Persistence;
using Microsoft.EntityFrameworkCore;
using Orders.Contracts;
using Wolverine;

namespace CatalogInventory.Features;

/// <summary>Reserves every line of a placed order, or none of them.</summary>
public static class OrderPlacedHandler
{
    public static async Task Handle(
        OrderPlaced @event, CatalogInventoryDbContext db, IMessageBus bus, CancellationToken cancellationToken)
    {
        var productIds = @event.Lines.Select(line => line.ProductId).ToList();
        var items = await db.StockItems
            .Include(item => item.Reservations)
            .Where(item => productIds.Contains(item.ProductId))
            .ToDictionaryAsync(item => item.ProductId, cancellationToken);

        foreach (var line in @event.Lines)
        {
            if (!items.TryGetValue(line.ProductId, out var item) || !item.Reserve(@event.OrderId, line.Quantity).IsSuccess)
            {
                // Nothing was saved yet. Drop the changes so no line stays reserved.
                db.ChangeTracker.Clear();
                await bus.PublishAsync(new StockReservationFailed(@event.OrderId, "There is not enough free stock."));
                return;
            }
        }

        foreach (var item in items.Values)
        {
            await bus.PublishEventsAsync(item);
        }

        await bus.PublishAsync(new StockReserved(@event.OrderId));
    }
}
