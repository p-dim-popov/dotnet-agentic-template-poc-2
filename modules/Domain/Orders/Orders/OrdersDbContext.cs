using Microsoft.EntityFrameworkCore;
using Orders.Entities;
using Platform.Persistence;

namespace Orders;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : ModuleDbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
