using Orders.Contracts;
using Orders.Entities;
using Platform.Kernel;
using Wolverine;

namespace Orders.Commands;

public static class RejectOrderHandler
{
    public static async Task<Result> Handle(
        RejectOrder command,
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

        var result = order.Reject(command.Reason, time.GetUtcNow());
        await bus.PublishEventsAsync(order);
        return result;
    }
}
