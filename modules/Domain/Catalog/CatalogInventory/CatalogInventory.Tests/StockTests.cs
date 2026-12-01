using Catalog.Contracts;
using Catalog.Domain;
using CatalogInventory.Contracts;
using CatalogInventory.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Orders.Contracts;
using Platform.Kernel;
using Platform.Money;
using Wolverine.Tracking;

namespace CatalogInventory.Tests;

public sealed class StockTests(TestHost host)
{
    [Fact]
    public async Task A_new_product_gets_a_stock_item()
    {
        var productId = await CreateProduct("SKU-STOCK-1");

        var item = await FindStock(productId);

        Assert.Equal(0, item.OnHand);
    }

    [Fact]
    public async Task Receiving_stock_for_an_empty_product_tells_the_core_module()
    {
        var productId = await CreateProduct("SKU-STOCK-2");

        var session = await host.Host.InvokeMessageAndWaitAsync(new ReceiveStock(productId, 10));

        Assert.Equal(productId, session.Sent.SingleMessage<StockReplenished>().ProductId);
        Assert.Equal(10, (await FindStock(productId)).Available);
    }

    [Fact]
    public async Task A_placed_order_reserves_every_line()
    {
        var tea = await CreateProduct("SKU-STOCK-3A", stock: 5);
        var pot = await CreateProduct("SKU-STOCK-3B", stock: 2);
        var placed = new OrderPlaced(
            Guid.CreateVersion7(), Guid.CreateVersion7(), [new(tea, 5), new(pot, 1)]);

        var session = await host.Host.SendMessageAndWaitAsync(placed);

        // No Orders module runs in this test host, so its events have no route.
        Assert.Equal(placed.OrderId, session.NoRoutes.SingleMessage<StockReserved>().OrderId);
        Assert.Equal(0, (await FindStock(tea)).Available);
        Assert.Equal(1, (await FindStock(pot)).Available);

        // The core module handled StockDepleted and took the product off sale.
        var onSale = await host.InScope(services => services.GetRequiredService<CatalogInventoryDbContext>()
            .Set<Product>().Where(product => product.Id == tea).Select(product => product.IsAvailable)
            .SingleAsync(TestContext.Current.CancellationToken));
        Assert.False(onSale);
    }

    [Fact]
    public async Task An_order_that_does_not_fit_reserves_nothing()
    {
        var tea = await CreateProduct("SKU-STOCK-4A", stock: 5);
        var pot = await CreateProduct("SKU-STOCK-4B", stock: 1);
        var placed = new OrderPlaced(
            Guid.CreateVersion7(), Guid.CreateVersion7(), [new(tea, 2), new(pot, 3)]);

        var session = await host.Host.SendMessageAndWaitAsync(placed);

        Assert.Equal(placed.OrderId, session.NoRoutes.SingleMessage<StockReservationFailed>().OrderId);
        Assert.Equal(5, (await FindStock(tea)).Available);
        Assert.Equal(1, (await FindStock(pot)).Available);
    }

    [Fact]
    public async Task The_same_order_delivered_twice_reserves_once()
    {
        var tea = await CreateProduct("SKU-STOCK-5", stock: 5);
        var placed = new OrderPlaced(Guid.CreateVersion7(), Guid.CreateVersion7(), [new(tea, 2)]);

        await host.Host.SendMessageAndWaitAsync(placed);
        await host.Host.SendMessageAndWaitAsync(placed);

        Assert.Equal(3, (await FindStock(tea)).Available);
    }

    [Fact]
    public async Task A_cancelled_order_gives_its_stock_back()
    {
        var tea = await CreateProduct("SKU-STOCK-6", stock: 2);
        var placed = new OrderPlaced(Guid.CreateVersion7(), Guid.CreateVersion7(), [new(tea, 2)]);
        await host.Host.SendMessageAndWaitAsync(placed);

        var session = await host.Host.SendMessageAndWaitAsync(new OrderCancelled(placed.OrderId, placed.CustomerId));

        Assert.Equal(tea, session.Sent.SingleMessage<StockReplenished>().ProductId);
        Assert.Equal(2, (await FindStock(tea)).Available);
    }

    // Catalog owns products, so the test creates one the way an app does: with Catalog's command.
    private async Task<Guid> CreateProduct(string sku, int stock = 0)
    {
        var (_, created) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(
            new CreateProduct(sku, sku, new Money(5m, Currency.Eur)));

        if (stock > 0)
        {
            await host.Host.InvokeMessageAndWaitAsync(new ReceiveStock(created!.Value, stock));
        }

        return created!.Value;
    }

    private Task<Domain.StockItem> FindStock(Guid productId) => host.InScope(services =>
        services.GetRequiredService<CatalogInventoryDbContext>().StockItems
            .AsNoTracking()
            .SingleAsync(item => item.ProductId == productId, TestContext.Current.CancellationToken));
}
