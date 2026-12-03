namespace Orders.Entities;

public enum OrderStatus
{
    /// <summary>Waiting for stock.</summary>
    Placed = 0,

    /// <summary>Stock is reserved. Ready to ship.</summary>
    Confirmed = 1,

    Shipped = 2,

    /// <summary>Could not be fulfilled. Final.</summary>
    Rejected = 3,

    /// <summary>Cancelled by the customer or the shop. Final.</summary>
    Cancelled = 4,
}
