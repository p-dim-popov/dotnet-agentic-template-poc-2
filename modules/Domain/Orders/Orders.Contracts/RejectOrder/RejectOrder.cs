namespace Orders.Contracts;

/// <summary>Rejects a placed order that cannot be fulfilled.</summary>
public sealed record RejectOrder(Guid OrderId, string Reason);
