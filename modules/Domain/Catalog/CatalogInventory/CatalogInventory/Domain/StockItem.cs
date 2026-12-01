using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace CatalogInventory.Domain;

/// <summary>The stock of one product. The product belongs to Catalog, so the link is a guest entity.</summary>
[Index(nameof(ProductId), IsUnique = true)]
public sealed class StockItem : AggregateRoot
{
    private StockItem()
    {
    }

    internal StockItem(Guid productId) => ProductId = productId;

    public Guid ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public int OnHand { get; private set; }

    public int Reserved { get; private set; }

    public int Available => OnHand - Reserved;
}
