namespace Storefront.Features.Orders;

internal sealed record MyOrdersResponse(
    Guid Id,
    string Status,
    decimal Total,
    string Currency,
    DateTimeOffset PlacedAt,
    bool CanCancel,
    IReadOnlyList<MyOrdersLine> Lines);

internal sealed record MyOrdersLine(string Product, int Quantity);
