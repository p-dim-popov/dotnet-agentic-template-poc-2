using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;

namespace Platform.Http;

public static class HostMapping
{
    /// <summary>
    /// Builds the request pipeline and maps every module. An Experience module is an app:
    /// its endpoints and its frontend are scoped to the app's hostnames with the standard RequireHost matcher.
    /// </summary>
    public static WebApplication MapModules(this WebApplication app)
    {
        var catalog = app.Services.GetRequiredService<ModuleCatalog>();
        var hostnames = app.Services.GetRequiredService<AppHostnames>();

        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseWebSockets();
        app.UseAuthentication();
        app.UseAuthorization();

        foreach (var module in catalog.Modules)
        {
            if (module.Tier != Tier.Experience)
            {
                module.Module.MapEndpoints(app);
                continue;
            }

            var group = app.MapGroup(string.Empty).WithGroupName(OpenApiDocuments.NameOf(module.ShortName));

            if (!hostnames.SingleApp)
            {
                group.RequireHost([.. hostnames.HostsOf(module.ShortName)]);
            }

            module.Module.MapEndpoints(group);
            group.MapFrontend(module.ShortName);
        }

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        return app;
    }
}
