using Orders.Contracts;
using Orders.Domain;
using Platform.Kernel;
using Wolverine;

namespace Orders.Application.Features;

public static class ConfirmOrderHandler
{
    public static async Task<Result> Handle(
        ConfirmOrder command, IOrderRepository orders, IMessageBus bus, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            return OrderErrors.NotFound;
        }

        var result = order.Confirm();
        await bus.PublishEventsAsync(order);
        return result;
    }
}
