using CatalogInventory.Contracts;
using Orders.Contracts;

namespace Orders.Application.Features;

/// <summary>A policy: an event handler that answers with a command. Wolverine sends the returned command on.</summary>
public static class StockReservedHandler
{
    public static ConfirmOrder Handle(StockReserved @event) => new(@event.OrderId);
}
