using System.ComponentModel.DataAnnotations;

namespace Backoffice.Features.Inventory;

internal sealed record ReceiveStockRequest([property: Range(1, 10000)] int Quantity);
