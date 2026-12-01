using Integration.Identity.Persistence;
using Integration.Identity.Sessions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Integration)]

namespace Integration.Identity;

internal sealed class IdentityModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<IdentityDbContext>();
        builder.AddDemoData<IdentityDemoData>();

        // Session cookies are protected with keys from the database, so any instance can read them.
        // Tools that build the host without a database (dotnet-ef, the OpenAPI writer) keep the keys in memory.
        var dataProtection = builder.Services.AddDataProtection().SetApplicationName("modular-monolith");
        if (builder.Configuration.ModuleConnectionString(typeof(IdentityDbContext)) is not null)
        {
            dataProtection.PersistKeysToDbContext<IdentityDbContext>();
        }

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
