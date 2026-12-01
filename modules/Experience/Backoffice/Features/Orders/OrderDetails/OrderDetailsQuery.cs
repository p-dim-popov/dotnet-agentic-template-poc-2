using Microsoft.EntityFrameworkCore;
using Orders.Domain;
using Platform.Persistence;
using StorefrontUsers.Domain;

namespace Backoffice.Features.Orders;

/// <summary>One query for one screen. It joins Orders with the customer's record in StorefrontUsers.</summary>
internal static class OrderDetailsQuery
{
    public static Task<OrderDetailsResponse?> RunAsync(
        ReadDbContext db, Guid orderId, CancellationToken cancellationToken) => (
            from order in db.Set<Order>()
            where order.Id == orderId
            join customer in db.Set<StorefrontUser>() on order.CustomerId equals customer.Id into customers
            from customer in customers.DefaultIfEmpty()
            select new OrderDetailsResponse(
                order.Id,
                order.Status.ToString(),
                customer == null ? "Unknown" : customer.DisplayName,
                order.Total.Amount,
                order.Total.Currency.Code,
                order.PlacedAt,
                order.RejectionReason,
                order.Lines
                    .OrderBy(line => line.ProductName)
                    .Select(line => new OrderDetailsLine(line.ProductName, line.Quantity, line.UnitPrice.Amount))
                    .ToList()))
        .SingleOrDefaultAsync(cancellationToken);
}
