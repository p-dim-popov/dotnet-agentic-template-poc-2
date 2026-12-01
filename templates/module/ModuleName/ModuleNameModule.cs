using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using ModuleName.Persistence;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace ModuleName;

internal sealed class ModuleNameModule : IModule
{
    public void Register(IHostApplicationBuilder builder) => builder.AddModuleDbContext<ModuleNameDbContext>();

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
