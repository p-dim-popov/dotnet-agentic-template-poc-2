using Microsoft.EntityFrameworkCore;
using Orders.Entities;
using Platform.Persistence;

namespace Backoffice.Features.Orders;

/// <summary>Reads bypass the domain: the projection selects only the columns the screen shows.</summary>
internal static class OrderListQuery
{
    public static async Task<IReadOnlyList<OrderListResponse>> RunAsync(
        ReadDbContext db, CancellationToken cancellationToken) => await db.Set<Order>()
        .OrderByDescending(order => order.PlacedAt)
        .Take(200)
        .Select(order => new OrderListResponse(
            order.Id,
            order.Status.ToString(),
            order.Total.Amount,
            order.Total.Currency.Code,
            order.Lines.Sum(line => line.Quantity),
            order.PlacedAt))
        .ToListAsync(cancellationToken);
}
