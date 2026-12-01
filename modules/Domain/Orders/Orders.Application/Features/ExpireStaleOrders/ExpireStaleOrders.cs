using Platform.Scheduling;

namespace Orders.Application.Features;

/// <summary>A scheduled job, every minute. It is a message like any other, and it stays inside the module.</summary>
[RecurringJob("* * * * *")]
public sealed record ExpireStaleOrders
{
    /// <summary>How long an order may wait for stock.</summary>
    public static readonly TimeSpan WaitLimit = TimeSpan.FromMinutes(15);
}
