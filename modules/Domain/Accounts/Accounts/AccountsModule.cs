using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;

[assembly: ModuleTier(Tier.Domain)]

namespace Accounts;

internal sealed class AccountsModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddModuleDbContext<AccountsDbContext>();
        builder.AddDemoData<AccountsDemoData>();

        // Session cookies are protected with keys from the database, so any instance can read them.
        // Tools that build the host without a database (dotnet-ef, the OpenAPI writer) keep the keys in memory.
        var dataProtection = builder.Services.AddDataProtection().SetApplicationName("modular-monolith");
        if (builder.Configuration.ModuleConnectionString(typeof(AccountsDbContext)) is not null)
        {
            dataProtection.PersistKeysToDbContext<AccountsDbContext>();
        }
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
