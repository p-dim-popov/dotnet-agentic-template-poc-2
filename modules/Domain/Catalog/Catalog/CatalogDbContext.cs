using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace Catalog;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : ModuleDbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}
