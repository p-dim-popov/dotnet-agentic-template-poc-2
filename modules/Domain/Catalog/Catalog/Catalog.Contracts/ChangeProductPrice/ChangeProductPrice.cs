using Platform.Money;

namespace Catalog.Contracts;

public sealed record ChangeProductPrice(Guid ProductId, Money Price);
