using StorefrontUsers.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace StorefrontUsers;

internal sealed class StorefrontUsersModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<StorefrontUsersDbContext>();
        builder.AddDemoData<StorefrontUsersDemoData>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
