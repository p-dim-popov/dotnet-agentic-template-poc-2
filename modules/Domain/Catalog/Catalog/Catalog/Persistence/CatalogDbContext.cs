using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace Catalog.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : ModuleDbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}
