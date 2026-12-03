using Platform.Kernel;

namespace CatalogInventory.Domain;

internal static class InventoryErrors
{
    public static readonly Error StockItemNotFound =
        Error.NotFound("catalog_inventory.stock_item_not_found", "No stock is kept for this product.");

    public static readonly Error NotEnoughStock =
        Error.Rule("catalog_inventory.not_enough_stock", "There is not enough free stock.");
}
