using Microsoft.EntityFrameworkCore;
using Orders.Contracts;
using Wolverine;

namespace CatalogInventory;

public static class OrderCancelledHandler
{
    public static async Task Handle(
        OrderCancelled @event, CatalogInventoryDbContext db, IMessageBus bus, CancellationToken cancellationToken)
    {
        var items = await db.StockItems
            .Include(item => item.Reservations)
            .Where(item => item.Reservations.Any(reservation => reservation.OrderId == @event.OrderId))
            .ToListAsync(cancellationToken);

        foreach (var item in items)
        {
            item.Release(@event.OrderId);
            await bus.PublishEventsAsync(item);
        }
    }
}
