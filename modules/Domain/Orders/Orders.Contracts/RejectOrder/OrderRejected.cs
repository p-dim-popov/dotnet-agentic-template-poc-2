using Platform.Messaging;

namespace Orders.Contracts;

public sealed record OrderRejected(Guid OrderId, Guid CustomerId, string Reason) : IIntegrationEvent;
