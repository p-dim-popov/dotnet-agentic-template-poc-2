using Orders.Contracts;
using Orders.Domain;
using Platform.Kernel;
using Wolverine;

namespace Orders.Application.Features;

public static class CancelOrderHandler
{
    public static async Task<Result> Handle(
        CancelOrder command,
        IOrderRepository orders,
        TimeProvider time,
        IMessageBus bus,
        CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(command.OrderId, cancellationToken);

        // Another customer's order looks the same as a missing one.
        if (order is null || (command.OnlyForCustomerId is { } customerId && order.CustomerId != customerId))
        {
            return OrderErrors.NotFound;
        }

        var result = order.Cancel(time.GetUtcNow());
        await bus.PublishEventsAsync(order);
        return result;
    }
}
