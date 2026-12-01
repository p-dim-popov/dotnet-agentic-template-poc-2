using Platform.Messaging;
using Platform.Money;

namespace Catalog.Contracts;

public sealed record ProductPriceChanged(Guid ProductId, Money Price) : IIntegrationEvent;
