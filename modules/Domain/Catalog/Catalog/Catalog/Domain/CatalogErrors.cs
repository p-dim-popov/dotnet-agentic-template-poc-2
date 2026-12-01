using Platform.Kernel;

namespace Catalog.Domain;

internal static class CatalogErrors
{
    public static readonly Error ProductNotFound =
        Error.NotFound("catalog.product_not_found", "The product does not exist.");

    public static readonly Error SkuTaken =
        Error.Conflict("catalog.sku_taken", "Another product already uses this SKU.");

    public static readonly Error CurrencyChange =
        Error.Rule("catalog.currency_change", "A product keeps the currency it was created with.");
}
