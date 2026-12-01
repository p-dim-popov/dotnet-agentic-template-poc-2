using Orders.Contracts;
using Orders.Domain;
using Wolverine;

namespace Orders.Application;

/// <summary>Translates the domain events of an order into small public integration events.</summary>
internal static class OrderEventPublisher
{
    public static async Task PublishEventsAsync(this IMessageBus bus, Order order)
    {
        foreach (var domainEvent in order.DomainEvents)
        {
            object integrationEvent = domainEvent switch
            {
                OrderEvents.Placed placed => new OrderPlaced(
                    placed.Order.Id,
                    placed.Order.CustomerId,
                    [.. placed.Order.Lines.Select(line => new OrderPlacedLine(line.ProductId, line.Quantity))]),
                OrderEvents.Confirmed confirmed => new OrderConfirmed(confirmed.Order.Id, confirmed.Order.CustomerId),
                OrderEvents.Rejected rejected =>
                    new OrderRejected(rejected.Order.Id, rejected.Order.CustomerId, rejected.Reason),
                OrderEvents.Cancelled cancelled => new OrderCancelled(cancelled.Order.Id, cancelled.Order.CustomerId),
                OrderEvents.Shipped shipped => new OrderShipped(shipped.Order.Id, shipped.Order.CustomerId),
                _ => throw new InvalidOperationException($"No integration event for {domainEvent.GetType().Name}."),
            };

            await bus.PublishAsync(integrationEvent);
        }
    }
}
