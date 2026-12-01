using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Platform.Kernel;

/// <summary>The one registration point of a module. The host finds it by the tier attribute.</summary>
public interface IModule
{
    void Register(IHostApplicationBuilder builder);

    void MapEndpoints(IEndpointRouteBuilder app);
}
