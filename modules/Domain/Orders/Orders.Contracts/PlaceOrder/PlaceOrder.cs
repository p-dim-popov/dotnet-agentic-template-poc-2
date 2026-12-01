namespace Orders.Contracts;

/// <summary>Places an order for a customer. Returns the order id.</summary>
public sealed record PlaceOrder(Guid CustomerId, IReadOnlyList<PlaceOrderLine> Lines);

public sealed record PlaceOrderLine(Guid ProductId, int Quantity);
