using CatalogInventory.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace CatalogInventory;

internal sealed class CatalogInventoryModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<CatalogInventoryDbContext>();
        builder.AddDemoData<CatalogInventoryDemoData>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
