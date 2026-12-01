using Microsoft.EntityFrameworkCore;
using Orders.Domain;
using Platform.Persistence;

namespace Orders.Infrastructure.Persistence;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : ModuleDbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
