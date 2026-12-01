using Microsoft.EntityFrameworkCore;
using Orders.Domain;

namespace Orders.Infrastructure.Persistence;

/// <summary>Public because Wolverine's generated code constructs it.</summary>
public sealed class OrderRepository(OrdersDbContext db) : IOrderRepository
{
    public Task<Order?> FindAsync(Guid orderId, CancellationToken cancellationToken) => db.Orders
        .Include(order => order.Lines)
        .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public async Task<IReadOnlyList<Order>> ListPlacedBeforeAsync(
        DateTimeOffset cutoff, CancellationToken cancellationToken) => await db.Orders
        .Include(order => order.Lines)
        .Where(order => order.Status == OrderStatus.Placed && order.PlacedAt < cutoff)
        .ToListAsync(cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
