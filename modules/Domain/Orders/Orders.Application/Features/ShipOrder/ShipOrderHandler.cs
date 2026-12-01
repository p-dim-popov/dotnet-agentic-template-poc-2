using Orders.Contracts;
using Orders.Domain;
using Platform.Kernel;
using Wolverine;

namespace Orders.Application.Features;

public static class ShipOrderHandler
{
    public static async Task<Result> Handle(
        ShipOrder command,
        IOrderRepository orders,
        TimeProvider time,
        IMessageBus bus,
        CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            return OrderErrors.NotFound;
        }

        var result = order.Ship(time.GetUtcNow());
        await bus.PublishEventsAsync(order);
        return result;
    }
}
