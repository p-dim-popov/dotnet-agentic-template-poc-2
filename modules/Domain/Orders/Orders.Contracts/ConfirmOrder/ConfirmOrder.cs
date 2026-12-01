namespace Orders.Contracts;

/// <summary>Confirms a placed order once its stock is reserved.</summary>
public sealed record ConfirmOrder(Guid OrderId);
