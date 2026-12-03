using Platform.Kernel;
using Platform.Money;

namespace Orders.Entities;

/// <summary>One product on an order, with the name and price at the time of the order.</summary>
public sealed class OrderLine : Entity
{
    private OrderLine()
    {
    }

    internal OrderLine(Guid productId, string productName, Money unitPrice, int quantity)
    {
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = null!;

    public Money UnitPrice { get; private set; } = null!;

    public int Quantity { get; private set; }

    public Money LineTotal => UnitPrice.Multiply(Quantity);
}
