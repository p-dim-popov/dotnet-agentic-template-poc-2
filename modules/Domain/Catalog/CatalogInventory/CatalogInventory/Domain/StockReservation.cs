using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace CatalogInventory.Domain;

[Index(nameof(OrderId))]
public sealed class StockReservation : Entity
{
    private StockReservation()
    {
    }

    internal StockReservation(Guid orderId, int quantity)
    {
        OrderId = orderId;
        Quantity = quantity;
    }

    public Guid StockItemId { get; private set; }

    public Guid OrderId { get; private set; }

    public int Quantity { get; private set; }
}
