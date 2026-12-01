using CatalogInventory.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace CatalogInventory.Persistence;

public sealed class CatalogInventoryDbContext(DbContextOptions<CatalogInventoryDbContext> options)
    : ModuleDbContext(options)
{
    public DbSet<StockItem> StockItems => Set<StockItem>();
}
