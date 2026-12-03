using Orders.Entities;
using Platform.Money;

namespace Orders.Tests;

/// <summary>The aggregate's rules, with no database.</summary>
public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_placed_order_totals_its_lines()
    {
        var order = Order.Place(Guid.CreateVersion7(), [Line(2, 6.50m), Line(1, 48m)], Now).Value!;

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(new Money(61m, Currency.Eur), order.Total);
        Assert.IsType<OrderEvents.Placed>(Assert.Single(order.DomainEvents));
    }

    [Theory]
    [InlineData(0, "orders.quantity_out_of_range")]
    [InlineData(101, "orders.quantity_out_of_range")]
    public void A_line_holds_between_1_and_100_units(int quantity, string code) =>
        Assert.Equal(code, Order.Place(Guid.CreateVersion7(), [Line(quantity, 1m)], Now).Error!.Code);

    [Fact]
    public void An_order_needs_a_line() =>
        Assert.Equal("orders.no_lines", Order.Place(Guid.CreateVersion7(), [], Now).Error!.Code);

    [Fact]
    public void A_product_appears_once()
    {
        var line = Line(1, 1m);

        Assert.Equal("orders.duplicate_product", Order.Place(Guid.CreateVersion7(), [line, line], Now).Error!.Code);
    }

    [Fact]
    public void Lines_share_one_currency()
    {
        var dollars = Line(1, 1m) with { UnitPrice = new Money(1m, Currency.Usd) };

        Assert.Equal(
            "orders.mixed_currencies", Order.Place(Guid.CreateVersion7(), [Line(1, 1m), dollars], Now).Error!.Code);
    }

    [Fact]
    public void An_unavailable_product_cannot_be_ordered()
    {
        var gone = Line(1, 1m) with { IsAvailable = false };

        Assert.Equal("orders.product_unavailable", Order.Place(Guid.CreateVersion7(), [gone], Now).Error!.Code);
    }

    [Fact]
    public void An_order_ships_only_after_it_is_confirmed()
    {
        var order = Placed();

        Assert.Equal("orders.stock_not_reserved", order.Ship(Now).Error!.Code);

        Assert.True(order.Confirm().IsSuccess);
        Assert.True(order.Ship(Now).IsSuccess);
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void A_shipped_order_cannot_be_cancelled()
    {
        var order = Placed();
        order.Confirm();
        order.Ship(Now);

        Assert.Equal("orders.already_shipped", order.Cancel(Now).Error!.Code);
    }

    [Fact]
    public void A_cancelled_order_cannot_be_confirmed()
    {
        var order = Placed();
        order.Cancel(Now);

        Assert.Equal("orders.not_waiting_for_stock", order.Confirm().Error!.Code);
    }

    [Fact]
    public void Repeating_a_transition_changes_nothing()
    {
        var order = Placed();
        order.Confirm();
        var events = order.DomainEvents.Count;

        Assert.True(order.Confirm().IsSuccess);
        Assert.Equal(events, order.DomainEvents.Count);
    }

    private static Order Placed() => Order.Place(Guid.CreateVersion7(), [Line(1, 1m)], Now).Value!;

    private static NewOrderLine Line(int quantity, decimal price) =>
        new(Guid.CreateVersion7(), "Tea", new Money(price, Currency.Eur), IsAvailable: true, quantity);
}
