using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;
using Yarp.ReverseProxy.Transforms;

namespace Platform.Http;

internal static class Frontends
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    /// <summary>
    /// Serves the frontend of one app on the same origin as its API.
    /// In development a request that matches no endpoint goes to the app's dev server, WebSocket included.
    /// In production the files come from <c>wwwroot/&lt;app&gt;</c> in the host image.
    /// </summary>
    public static void MapFrontend(this RouteGroupBuilder group, string app)
    {
        var services = ((IEndpointRouteBuilder)group).ServiceProvider;
        var devServer = services.GetRequiredService<IConfiguration>()[$"Apps:DevServers:{app}"];

        if (!string.IsNullOrEmpty(devServer))
        {
            var devServerOrigin = new Uri(devServer).GetLeftPart(UriPartial.Authority);

            group.MapForwarder("/{**path}", devServer, transforms => transforms.AddRequestTransform(context =>
                {
                    // The Blazor dev server accepts its hot reload WebSocket only from its own origin.
                    if (context.ProxyRequest.Headers.Contains(HeaderNames.Origin))
                    {
                        context.ProxyRequest.Headers.Remove(HeaderNames.Origin);
                        context.ProxyRequest.Headers.Add(HeaderNames.Origin, devServerOrigin);
                    }

                    return ValueTask.CompletedTask;
                }))
                .AllowAnonymous()
                .ExcludeFromDescription();
            return;
        }

        var files = services.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider;
        var root = app.ToLowerInvariant();

        if (!files.GetDirectoryContents(root).Exists)
        {
            return;
        }

        group.MapFallback("/{**path}", (string? path) =>
            {
                var file = files.GetFileInfo($"{root}/{path}");

                // A path with no file behind it is a client-side route, so it gets the app's start page.
                if (!file.Exists || file.IsDirectory)
                {
                    file = files.GetFileInfo($"{root}/index.html");
                }

                return ToResult(file);
            })
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    private static IResult ToResult(IFileInfo file)
    {
        if (!ContentTypes.TryGetContentType(file.Name, out var contentType))
        {
            contentType = "application/octet-stream";
        }

        return file.PhysicalPath is { } path
            ? TypedResults.PhysicalFile(path, contentType, lastModified: file.LastModified, enableRangeProcessing: true)
            : TypedResults.Stream(file.CreateReadStream(), contentType, lastModified: file.LastModified);
    }
}
