using Catalog.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace Catalog;

internal sealed class CatalogModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<CatalogDbContext>();
        builder.AddDemoData<CatalogDemoData>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
