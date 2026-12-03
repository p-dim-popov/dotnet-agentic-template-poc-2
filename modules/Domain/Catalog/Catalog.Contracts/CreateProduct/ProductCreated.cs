using Platform.Messaging;

namespace Catalog.Contracts;

public sealed record ProductCreated(Guid ProductId, string Sku) : IIntegrationEvent;
