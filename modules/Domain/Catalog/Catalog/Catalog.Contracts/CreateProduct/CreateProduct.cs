using Platform.Money;

namespace Catalog.Contracts;

/// <summary>Adds a product to the catalog. Returns the product id.</summary>
public sealed record CreateProduct(string Sku, string Name, Money Price);
