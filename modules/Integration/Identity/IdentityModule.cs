using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;

[assembly: ModuleTier(Tier.Integration)]

namespace Integration.Identity;

internal sealed class IdentityModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        // Every Experience module in this host is an app with its own sign-in.
        var apps = builder.Modules().InTier(Tier.Experience).Select(module => module.ShortName).ToList();
        if (apps.Count > 0 && builder is WebApplicationBuilder)
        {
            builder.AddAppSessions(apps);
        }
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
