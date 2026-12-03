using Platform.Kernel;
using Platform.Money;

namespace Orders.Entities;

/// <summary>
/// The order aggregate. Every rule about an order's life is a method here, so no handler repeats one.
/// </summary>
public sealed class Order : AggregateRoot
{
    public const int MaxLines = 20;
    public const int MaxQuantityPerLine = 100;

    private readonly List<OrderLine> _lines = [];

    private Order()
    {
    }

    public Guid CustomerId { get; private set; }

    public OrderStatus Status { get; private set; }

    public Money Total { get; private set; } = null!;

    public DateTimeOffset PlacedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    internal static Result<Order> Place(Guid customerId, IReadOnlyList<NewOrderLine> lines, DateTimeOffset now)
    {
        if (lines.Count == 0)
        {
            return OrderErrors.NoLines;
        }

        if (lines.Count > MaxLines)
        {
            return OrderErrors.TooManyLines;
        }

        if (lines.Any(line => line.Quantity is < 1 or > MaxQuantityPerLine))
        {
            return OrderErrors.QuantityOutOfRange;
        }

        if (lines.Select(line => line.ProductId).Distinct().Count() != lines.Count)
        {
            return OrderErrors.DuplicateProduct;
        }

        if (lines.Any(line => !line.IsAvailable))
        {
            return OrderErrors.ProductUnavailable;
        }

        var currency = lines[0].UnitPrice.Currency;
        if (lines.Any(line => line.UnitPrice.Currency != currency))
        {
            return OrderErrors.MixedCurrencies;
        }

        var order = new Order { CustomerId = customerId, Status = OrderStatus.Placed, PlacedAt = now };
        order._lines.AddRange(lines.Select(line =>
            new OrderLine(line.ProductId, line.ProductName, line.UnitPrice, line.Quantity)));
        order.Total = order._lines.Aggregate(Money.Zero(currency), (sum, line) => sum.Add(line.LineTotal));
        order.Raise(new OrderEvents.Placed(order));

        return order;
    }

    /// <summary>Stock is reserved. Confirming twice changes nothing.</summary>
    internal Result Confirm()
    {
        if (Status == OrderStatus.Confirmed)
        {
            return Result.Success();
        }

        if (Status != OrderStatus.Placed)
        {
            return OrderErrors.NotWaitingForStock;
        }

        Status = OrderStatus.Confirmed;
        Raise(new OrderEvents.Confirmed(this));
        return Result.Success();
    }

    internal Result Reject(string reason, DateTimeOffset now)
    {
        if (Status == OrderStatus.Rejected)
        {
            return Result.Success();
        }

        if (Status != OrderStatus.Placed)
        {
            return OrderErrors.NotWaitingForStock;
        }

        Status = OrderStatus.Rejected;
        RejectionReason = reason;
        ClosedAt = now;
        Raise(new OrderEvents.Rejected(this, reason));
        return Result.Success();
    }

    internal Result Cancel(DateTimeOffset now)
    {
        if (Status == OrderStatus.Cancelled)
        {
            return Result.Success();
        }

        if (Status == OrderStatus.Shipped)
        {
            return OrderErrors.AlreadyShipped;
        }

        if (Status == OrderStatus.Rejected)
        {
            return OrderErrors.AlreadyClosed;
        }

        Status = OrderStatus.Cancelled;
        ClosedAt = now;
        Raise(new OrderEvents.Cancelled(this));
        return Result.Success();
    }

    internal Result Ship(DateTimeOffset now)
    {
        if (Status == OrderStatus.Shipped)
        {
            return Result.Success();
        }

        if (Status == OrderStatus.Placed)
        {
            return OrderErrors.StockNotReserved;
        }

        if (Status != OrderStatus.Confirmed)
        {
            return OrderErrors.AlreadyClosed;
        }

        Status = OrderStatus.Shipped;
        ClosedAt = now;
        Raise(new OrderEvents.Shipped(this));
        return Result.Success();
    }
}

/// <summary>What the aggregate needs to know about a product to put it on an order.</summary>
public sealed record NewOrderLine(Guid ProductId, string ProductName, Money UnitPrice, bool IsAvailable, int Quantity);
