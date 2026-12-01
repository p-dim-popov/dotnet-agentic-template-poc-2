using Orders.Contracts;
using Orders.Domain;
using Platform.Kernel;
using Wolverine;

namespace Orders.Application.Features;

public static class PlaceOrderHandler
{
    public static async Task<Result<Guid>> Handle(
        PlaceOrder command,
        IOrderRepository orders,
        IProductLookup products,
        TimeProvider time,
        IMessageBus bus,
        CancellationToken cancellationToken)
    {
        var found = await products.FindAsync([.. command.Lines.Select(line => line.ProductId)], cancellationToken);
        if (command.Lines.Any(line => !found.ContainsKey(line.ProductId)))
        {
            return OrderErrors.ProductNotFound;
        }

        var lines = command.Lines.Select(line => found[line.ProductId].ToLine(line.Quantity)).ToList();
        var placed = Order.Place(command.CustomerId, lines, time.GetUtcNow());
        if (!placed.IsSuccess)
        {
            return placed.Error;
        }

        orders.Add(placed.Value);
        await bus.PublishEventsAsync(placed.Value);

        return placed.Value.Id;
    }
}
