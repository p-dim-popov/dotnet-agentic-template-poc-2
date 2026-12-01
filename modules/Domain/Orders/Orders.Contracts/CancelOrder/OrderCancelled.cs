using Platform.Messaging;

namespace Orders.Contracts;

public sealed record OrderCancelled(Guid OrderId, Guid CustomerId) : IIntegrationEvent;
