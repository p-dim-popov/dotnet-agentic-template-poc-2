namespace Backoffice.Features.Orders;

internal sealed record OrderListResponse(
    Guid Id, string Status, decimal Total, string Currency, int Units, DateTimeOffset PlacedAt);
