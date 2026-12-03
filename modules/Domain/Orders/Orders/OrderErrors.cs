using Orders.Entities;
using Platform.Kernel;

namespace Orders;

internal static class OrderErrors
{
    public static readonly Error NotFound = Error.NotFound("orders.order_not_found", "The order does not exist.");

    public static readonly Error ProductNotFound =
        Error.Rule("orders.product_not_found", "A product on the order does not exist.");

    public static readonly Error NoLines = Error.Rule("orders.no_lines", "An order needs at least one line.");

    public static readonly Error TooManyLines =
        Error.Rule("orders.too_many_lines", $"An order holds at most {Order.MaxLines} lines.");

    public static readonly Error QuantityOutOfRange = Error.Rule(
        "orders.quantity_out_of_range", $"A line holds between 1 and {Order.MaxQuantityPerLine} units.");

    public static readonly Error DuplicateProduct =
        Error.Rule("orders.duplicate_product", "A product appears on one line only.");

    public static readonly Error ProductUnavailable =
        Error.Rule("orders.product_unavailable", "A product on the order is not available.");

    public static readonly Error MixedCurrencies =
        Error.Rule("orders.mixed_currencies", "Every line of an order uses the same currency.");

    public static readonly Error NotWaitingForStock =
        Error.Conflict("orders.not_waiting_for_stock", "The order is no longer waiting for stock.");

    public static readonly Error StockNotReserved =
        Error.Conflict("orders.stock_not_reserved", "The order cannot ship before its stock is reserved.");

    public static readonly Error AlreadyShipped =
        Error.Conflict("orders.already_shipped", "A shipped order cannot be cancelled.");

    public static readonly Error AlreadyClosed =
        Error.Conflict("orders.already_closed", "The order is closed.");
}
