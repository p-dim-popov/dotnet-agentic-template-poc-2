using System.ComponentModel.DataAnnotations;

namespace Backoffice.Catalog.Commands;

internal sealed record ChangeProductPriceRequest(
    [property: Range(0.01, 100000)] decimal Price,
    [property: Required, RegularExpression("^[A-Z]{3}$")] string Currency);
