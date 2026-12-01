using Catalog.Contracts;
using CatalogInventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orders.Contracts;
using Orders.Domain;
using Orders.Infrastructure.Persistence;
using Platform.Kernel;
using Platform.Money;
using Wolverine.Tracking;

namespace Orders.Tests;

/// <summary>The handlers against PostgreSQL. Inventory's events are sent by hand: that module is not in this host.</summary>
public sealed class OrderFlowTests(TestHost host)
{
    [Fact]
    public async Task Placing_an_order_saves_it_and_publishes_the_event_together()
    {
        var productId = await CreateProduct("SKU-ORDER-1", 6.50m);
        var customerId = Guid.CreateVersion7();

        var (session, result) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(
            new PlaceOrder(customerId, [new(productId, 3)]));

        Assert.True(result!.IsSuccess);
        var published = session.NoRoutes.SingleMessage<OrderPlaced>();
        Assert.Equal(result.Value, published.OrderId);
        Assert.Equal(3, Assert.Single(published.Lines).Quantity);

        var order = await Find(result.Value);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(new Money(19.50m, Currency.Eur), order.Total);
        Assert.Equal("SKU-ORDER-1", Assert.Single(order.Lines).ProductName);
    }

    [Fact]
    public async Task An_unknown_product_is_refused()
    {
        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(
            new PlaceOrder(Guid.CreateVersion7(), [new(Guid.CreateVersion7(), 1)]));

        Assert.Equal("orders.product_not_found", result!.Error!.Code);
    }

    [Fact]
    public async Task The_policy_confirms_the_order_when_stock_is_reserved()
    {
        var orderId = await PlaceOrder("SKU-ORDER-2");

        var session = await host.Host.SendMessageAndWaitAsync(new StockReserved(orderId));

        Assert.Equal(orderId, session.Executed.SingleMessage<ConfirmOrder>().OrderId);
        Assert.Equal(orderId, session.NoRoutes.SingleMessage<OrderConfirmed>().OrderId);
        Assert.Equal(OrderStatus.Confirmed, (await Find(orderId)).Status);
    }

    [Fact]
    public async Task The_policy_rejects_the_order_when_stock_runs_out()
    {
        var orderId = await PlaceOrder("SKU-ORDER-3");

        await host.Host.SendMessageAndWaitAsync(new StockReservationFailed(orderId, "No stock."));

        var order = await Find(orderId);
        Assert.Equal(OrderStatus.Rejected, order.Status);
        Assert.Equal("No stock.", order.RejectionReason);
    }

    [Fact]
    public async Task A_customer_cancels_only_their_own_order()
    {
        var orderId = await PlaceOrder("SKU-ORDER-4");
        var someoneElse = Guid.CreateVersion7();

        var (_, refused) = await host.Host.InvokeMessageAndWaitAsync<Result>(new CancelOrder(orderId, someoneElse));
        Assert.Equal("orders.order_not_found", refused!.Error!.Code);

        var owner = (await Find(orderId)).CustomerId;
        var (session, cancelled) = await host.Host.InvokeMessageAndWaitAsync<Result>(new CancelOrder(orderId, owner));
        Assert.True(cancelled!.IsSuccess);
        Assert.Equal(orderId, session.NoRoutes.SingleMessage<OrderCancelled>().OrderId);
    }

    [Fact]
    public async Task Shipping_before_confirmation_is_refused_and_changes_nothing()
    {
        var orderId = await PlaceOrder("SKU-ORDER-5");

        var (session, result) = await host.Host.InvokeMessageAndWaitAsync<Result>(new ShipOrder(orderId));

        Assert.Equal("orders.stock_not_reserved", result!.Error!.Code);
        Assert.Empty(session.NoRoutes.MessagesOf<OrderShipped>());
        Assert.Equal(OrderStatus.Placed, (await Find(orderId)).Status);
    }

    [Fact]
    public async Task The_database_refuses_a_line_for_a_product_that_does_not_exist()
    {
        // The domain keeps only the product id. The constraint to Catalog's table still holds.
        var orderId = await PlaceOrder("SKU-ORDER-6");

        var failure = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => host.InScope(services =>
            services.GetRequiredService<OrdersDbContext>().Database.ExecuteSqlAsync(
                $"update orders.order_lines set product_id = {Guid.CreateVersion7()} where order_id = {orderId}",
                TestContext.Current.CancellationToken)));

        Assert.Equal("fk_order_lines_products_product_id", failure.ConstraintName);
    }

    private async Task<Guid> PlaceOrder(string sku)
    {
        var productId = await CreateProduct(sku, 5m);
        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(
            new PlaceOrder(Guid.CreateVersion7(), [new(productId, 1)]));
        return result!.Value;
    }

    private async Task<Guid> CreateProduct(string sku, decimal price)
    {
        var (_, created) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(
            new CreateProduct(sku, sku, new Money(price, Currency.Eur)));
        return created!.Value;
    }

    private Task<Order> Find(Guid orderId) => host.InScope(services =>
        services.GetRequiredService<OrdersDbContext>().Orders
            .AsNoTracking()
            .Include(order => order.Lines)
            .SingleAsync(order => order.Id == orderId, TestContext.Current.CancellationToken));
}
