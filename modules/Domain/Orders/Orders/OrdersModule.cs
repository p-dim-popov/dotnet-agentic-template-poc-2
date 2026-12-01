using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orders.Application;
using Orders.Domain;
using Orders.Infrastructure.Catalog;
using Orders.Infrastructure.Persistence;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace Orders;

internal sealed class OrdersModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<OrdersDbContext>();
        builder.Services.AddScoped<IOrderRepository, OrderRepository>();
        builder.Services.AddScoped<IProductLookup, ProductLookup>();

    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
