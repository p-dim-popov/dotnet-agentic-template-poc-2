using Platform.Messaging;

namespace Orders.Contracts;

public sealed record OrderPlaced(Guid OrderId, Guid CustomerId, IReadOnlyList<OrderPlacedLine> Lines)
    : IIntegrationEvent;

public sealed record OrderPlacedLine(Guid ProductId, int Quantity);
