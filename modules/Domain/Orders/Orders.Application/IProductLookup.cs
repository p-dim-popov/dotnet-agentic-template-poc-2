using Orders.Domain;

namespace Orders.Application;

/// <summary>Reads what an order needs to know about products. The infrastructure layer reads Catalog's entities.</summary>
public interface IProductLookup
{
    /// <summary>Returns one entry per product that exists. A missing id has no entry.</summary>
    Task<IReadOnlyDictionary<Guid, ProductSnapshot>> FindAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken);
}

public sealed record ProductSnapshot(Guid ProductId, string Name, Platform.Money.Money Price, bool IsAvailable)
{
    internal NewOrderLine ToLine(int quantity) => new(ProductId, Name, Price, IsAvailable, quantity);
}
