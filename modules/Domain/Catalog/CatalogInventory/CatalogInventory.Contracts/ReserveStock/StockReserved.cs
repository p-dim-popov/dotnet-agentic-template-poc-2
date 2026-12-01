using Platform.Messaging;

namespace CatalogInventory.Contracts;

public sealed record StockReserved(Guid OrderId) : IIntegrationEvent;
