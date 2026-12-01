using Platform.Messaging;

namespace Orders.Contracts;

public sealed record OrderShipped(Guid OrderId, Guid CustomerId) : IIntegrationEvent;
