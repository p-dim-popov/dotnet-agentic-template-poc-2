using System.ComponentModel.DataAnnotations;

namespace Storefront.Features.Orders;

internal sealed record PlaceOrderRequest(
    [property: Required, MinLength(1), MaxLength(20)] IReadOnlyList<PlaceOrderRequestLine> Lines);

internal sealed record PlaceOrderRequestLine(Guid ProductId, [property: Range(1, 100)] int Quantity);
