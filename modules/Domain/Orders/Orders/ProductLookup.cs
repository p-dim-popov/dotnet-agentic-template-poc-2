using Catalog;
using Microsoft.EntityFrameworkCore;

namespace Orders;

/// <summary>Reads Catalog's products as guest entities. Public because Wolverine's generated code constructs it.</summary>
public sealed class ProductLookup(OrdersDbContext db) : IProductLookup
{
    public async Task<IReadOnlyDictionary<Guid, ProductSnapshot>> FindAsync(
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken) => await db.Set<Product>()
        .AsNoTracking()
        .Where(product => productIds.Contains(product.Id))
        .Select(product => new ProductSnapshot(product.Id, product.Name, product.Price, product.IsAvailable))
        .ToDictionaryAsync(product => product.ProductId, cancellationToken);
}
