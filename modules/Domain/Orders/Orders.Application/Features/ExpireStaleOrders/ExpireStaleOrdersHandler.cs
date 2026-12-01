using Microsoft.Extensions.Logging;
using Orders.Domain;
using Wolverine;

namespace Orders.Application.Features;

/// <summary>Rejects orders that waited too long for stock, so no order hangs when an event is lost.</summary>
public static class ExpireStaleOrdersHandler
{
    public static async Task Handle(
        ExpireStaleOrders job,
        IOrderRepository orders,
        TimeProvider time,
        IMessageBus bus,
        ILogger<ExpireStaleOrders> logger,
        CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var stale = await orders.ListPlacedBeforeAsync(now - ExpireStaleOrders.WaitLimit, cancellationToken);

        foreach (var order in stale)
        {
            order.Reject("The stock was not confirmed in time.", now);
            await bus.PublishEventsAsync(order);
        }

        logger.LogInformation("Expired {Count} stale orders", stale.Count);
    }
}
