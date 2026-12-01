using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace CatalogInventory.Domain;

/// <summary>
/// The stock of one product: a small aggregate with explicit transitions.
/// The product belongs to Catalog, so the link is a guest entity.
/// </summary>
[Index(nameof(ProductId), IsUnique = true)]
public sealed class StockItem : AggregateRoot
{
    private readonly List<StockReservation> _reservations = [];

    private StockItem()
    {
    }

    internal StockItem(Guid productId) => ProductId = productId;

    public Guid ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public int OnHand { get; private set; }

    public int Reserved { get; private set; }

    public int Available => OnHand - Reserved;

    public IReadOnlyList<StockReservation> Reservations => _reservations;

    internal void Receive(int quantity)
    {
        var wasEmpty = Available <= 0;
        OnHand += quantity;

        if (wasEmpty && Available > 0)
        {
            Raise(new Replenished(ProductId));
        }
    }

    /// <summary>Reserves stock for an order. A second call for the same order changes nothing.</summary>
    internal Result Reserve(Guid orderId, int quantity)
    {
        if (_reservations.Any(reservation => reservation.OrderId == orderId))
        {
            return Result.Success();
        }

        if (quantity > Available)
        {
            return InventoryErrors.NotEnoughStock;
        }

        _reservations.Add(new StockReservation(orderId, quantity));
        Reserved += quantity;

        if (Available == 0)
        {
            Raise(new Depleted(ProductId));
        }

        return Result.Success();
    }

    /// <summary>Gives back what an order reserved. A call for an unknown order changes nothing.</summary>
    internal void Release(Guid orderId)
    {
        var reservation = _reservations.SingleOrDefault(candidate => candidate.OrderId == orderId);
        if (reservation is null)
        {
            return;
        }

        var wasEmpty = Available <= 0;
        _reservations.Remove(reservation);
        Reserved -= reservation.Quantity;

        if (wasEmpty && Available > 0)
        {
            Raise(new Replenished(ProductId));
        }
    }

    // Domain events. They stay inside this module.
    internal sealed record Depleted(Guid ProductId);

    internal sealed record Replenished(Guid ProductId);
}
