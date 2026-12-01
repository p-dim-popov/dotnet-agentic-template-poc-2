namespace Backoffice.Features.Orders;

internal sealed record OrderDetailsResponse(
    Guid Id,
    string Status,
    string Customer,
    decimal Total,
    string Currency,
    DateTimeOffset PlacedAt,
    string? RejectionReason,
    IReadOnlyList<OrderDetailsLine> Lines);

internal sealed record OrderDetailsLine(string Product, int Quantity, decimal UnitPrice);
