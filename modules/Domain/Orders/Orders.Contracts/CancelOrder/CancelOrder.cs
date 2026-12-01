namespace Orders.Contracts;

/// <summary>
/// Cancels an order. An app that lets customers cancel passes <paramref name="OnlyForCustomerId"/>,
/// and the order then counts as not found for anyone else. The handler is the same for every app.
/// </summary>
public sealed record CancelOrder(Guid OrderId, Guid? OnlyForCustomerId = null);
