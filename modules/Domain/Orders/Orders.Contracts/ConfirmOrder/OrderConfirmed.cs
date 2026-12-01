using Platform.Messaging;

namespace Orders.Contracts;

public sealed record OrderConfirmed(Guid OrderId, Guid CustomerId) : IIntegrationEvent;
