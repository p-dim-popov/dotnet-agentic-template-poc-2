using CatalogInventory.Contracts;
using Orders.Contracts;

namespace Orders.EventHandlers;

/// <summary>A policy: when stock cannot be reserved, the order is rejected.</summary>
public static class StockReservationFailedHandler
{
    public static RejectOrder Handle(StockReservationFailed @event) => new(@event.OrderId, @event.Reason);
}
