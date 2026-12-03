namespace Orders.Entities;

/// <summary>Loads and stores the order aggregate. Queries for screens do not come through here.</summary>
public interface IOrderRepository
{
    Task<Order?> FindAsync(Guid orderId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> ListPlacedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);

    void Add(Order order);
}
