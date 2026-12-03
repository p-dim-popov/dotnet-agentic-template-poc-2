namespace Orders.Entities;

/// <summary>Domain events. They stay inside the module. The application layer turns them into integration events.</summary>
internal static class OrderEvents
{
    internal sealed record Placed(Order Order);

    internal sealed record Confirmed(Order Order);

    internal sealed record Rejected(Order Order, string Reason);

    internal sealed record Cancelled(Order Order);

    internal sealed record Shipped(Order Order);
}
