using System.ComponentModel.DataAnnotations;

namespace Backoffice.Inventory.Commands;

internal sealed record ReceiveStockRequest([property: Range(1, 10000)] int Quantity);
