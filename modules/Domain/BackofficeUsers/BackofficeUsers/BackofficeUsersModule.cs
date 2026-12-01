using BackofficeUsers.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace BackofficeUsers;

internal sealed class BackofficeUsersModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<BackofficeUsersDbContext>();
        builder.AddDemoData<BackofficeUsersDemoData>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
