using CatalogInventory.Contracts;
using CatalogInventory.Domain;
using Wolverine;

namespace CatalogInventory.Features;

/// <summary>Translates the chosen domain events of a stock item into public integration events.</summary>
internal static class StockEvents
{
    public static async Task PublishEventsAsync(this IMessageBus bus, StockItem item)
    {
        foreach (var domainEvent in item.DomainEvents)
        {
            switch (domainEvent)
            {
                case StockItem.Depleted depleted:
                    await bus.PublishAsync(new StockDepleted(depleted.ProductId));
                    break;
                case StockItem.Replenished replenished:
                    await bus.PublishAsync(new StockReplenished(replenished.ProductId));
                    break;
            }
        }
    }
}
