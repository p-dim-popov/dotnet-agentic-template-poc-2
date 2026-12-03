using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace CatalogInventory;

public sealed class CatalogInventoryDbContext(DbContextOptions<CatalogInventoryDbContext> options)
    : ModuleDbContext(options)
{
    public DbSet<StockItem> StockItems => Set<StockItem>();
}
