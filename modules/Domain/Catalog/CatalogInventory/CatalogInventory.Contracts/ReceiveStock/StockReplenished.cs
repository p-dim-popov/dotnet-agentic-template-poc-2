using Platform.Messaging;

namespace CatalogInventory.Contracts;

/// <summary>A product that had no free stock has some again.</summary>
public sealed record StockReplenished(Guid ProductId) : IIntegrationEvent;
