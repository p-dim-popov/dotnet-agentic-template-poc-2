using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Validation;

namespace Backoffice.Web.Features.Catalog;

// These rules mirror the backend's rules, which are in openapi.json, so the user sees a mistake early.
// The backend holds the rule itself and checks every request again.

[ValidatableType]
internal sealed class NewProductModel
{
    [Required(ErrorMessage = "Enter a SKU.")]
    [StringLength(40, MinimumLength = 3, ErrorMessage = "A SKU has 3 to 40 characters.")]
    [RegularExpression("^[A-Z0-9-]+$", ErrorMessage = "A SKU has only capital letters, digits and dashes.")]
    public string? Sku { get; set; }

    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "A name has 1 to 200 characters.")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Enter a price.")]
    [Range(0.01, 100000, ErrorMessage = "A price is between 0.01 and 100000.")]
    public double? Price { get; set; }

    [Required(ErrorMessage = "Enter a currency.")]
    [RegularExpression("^[A-Z]{3}$", ErrorMessage = "A currency is three capital letters, such as EUR.")]
    public string? Currency { get; set; } = "EUR";
}

[ValidatableType]
internal sealed class ChangePriceModel
{
    [Required(ErrorMessage = "Enter a price.")]
    [Range(0.01, 100000, ErrorMessage = "A price is between 0.01 and 100000.")]
    public double? Price { get; set; }
}

[ValidatableType]
internal sealed class ReceiveStockModel
{
    [Required(ErrorMessage = "Enter a quantity.")]
    [Range(1, 10000, ErrorMessage = "A quantity is between 1 and 10000.")]
    public int? Quantity { get; set; }
}
