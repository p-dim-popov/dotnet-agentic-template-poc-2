using Microsoft.EntityFrameworkCore;
using Orders.Entities;
using Platform.Persistence;

namespace Storefront.Features.Orders;

/// <summary>The customer's own orders, newest first. Reads bypass the domain and project straight into the response.</summary>
internal static class MyOrdersQuery
{
    public static async Task<IReadOnlyList<MyOrdersResponse>> RunAsync(
        ReadDbContext db, Guid customerId, CancellationToken cancellationToken) => await db.Set<Order>()
        .Where(order => order.CustomerId == customerId)
        .OrderByDescending(order => order.PlacedAt)
        .Select(order => new MyOrdersResponse(
            order.Id,
            order.Status.ToString(),
            order.Total.Amount,
            order.Total.Currency.Code,
            order.PlacedAt,
            order.Status == OrderStatus.Placed || order.Status == OrderStatus.Confirmed,
            order.Lines
                .OrderBy(line => line.ProductName)
                .Select(line => new MyOrdersLine(line.ProductName, line.Quantity))
                .ToList()))
        .ToListAsync(cancellationToken);
}
