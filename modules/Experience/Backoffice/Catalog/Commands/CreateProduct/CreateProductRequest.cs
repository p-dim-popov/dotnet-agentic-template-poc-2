using System.ComponentModel.DataAnnotations;

namespace Backoffice.Catalog.Commands;

/// <summary>Shape rules only. They reach the OpenAPI document, so the generated client and the form know them.</summary>
internal sealed record CreateProductRequest(
    [property: Required, StringLength(40, MinimumLength = 3), RegularExpression("^[A-Z0-9-]+$")] string Sku,
    [property: Required, StringLength(200, MinimumLength = 1)] string Name,
    [property: Range(0.01, 100000)] decimal Price,
    [property: Required, RegularExpression("^[A-Z]{3}$")] string Currency);
