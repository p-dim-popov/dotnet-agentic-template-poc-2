using Platform.Messaging;

namespace CatalogInventory.Contracts;

/// <summary>The last free unit of a product was reserved.</summary>
public sealed record StockDepleted(Guid ProductId) : IIntegrationEvent;
