using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;

namespace Platform.Persistence;

internal sealed class PersistenceModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(PersistenceExtensions.DefaultConnectionName);

        builder.Services.AddDbContext<ReadDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .ReplaceService<IModelCacheKeyFactory, ReadModelCacheKeyFactory>());

        builder.Services.AddScoped<ModuleMigrator>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
