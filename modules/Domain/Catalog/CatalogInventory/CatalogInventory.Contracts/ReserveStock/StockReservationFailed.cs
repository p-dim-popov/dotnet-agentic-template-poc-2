using Platform.Messaging;

namespace CatalogInventory.Contracts;

public sealed record StockReservationFailed(Guid OrderId, string Reason) : IIntegrationEvent;
