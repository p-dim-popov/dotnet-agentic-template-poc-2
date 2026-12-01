namespace CatalogInventory.Contracts;

/// <summary>Books a delivery into stock.</summary>
public sealed record ReceiveStock(Guid ProductId, int Quantity);
