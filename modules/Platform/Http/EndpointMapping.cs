using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Platform.Http;

public static class EndpointMapping
{
    private const string Suffix = "Endpoint";

    /// <summary>Maps every <see cref="IEndpoint"/> of the assembly. An Experience module calls this from MapEndpoints.</summary>
    public static void MapEndpoints(this IEndpointRouteBuilder app, Assembly assembly)
    {
        var routes = new AppRoutes(
            app.MapGroup(RouteConventions.Api).AddEndpointFilter<AntiforgeryFilter>().ProducesProblem(StatusCodes.Status401Unauthorized),
            app.MapGroup(RouteConventions.Bff).AddEndpointFilter<AntiforgeryFilter>().ExcludeFromDescription());

        var endpoints = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IEndpoint).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var endpoint in endpoints)
        {
            var name = endpoint.Name.EndsWith(Suffix, StringComparison.Ordinal) ? endpoint.Name[..^Suffix.Length] : endpoint.Name;

            typeof(EndpointMapping)
                .GetMethod(nameof(MapOne), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(endpoint)
                .Invoke(null, [routes, name]);
        }
    }

    private static void MapOne<TEndpoint>(AppRoutes routes, string name)
        where TEndpoint : IEndpoint =>
        TEndpoint.Map(routes).WithMetadata(new OperationName(name));
}

/// <summary>The name of the slice. It becomes the operation id, so the generated client method carries the same name.</summary>
public sealed record OperationName(string Value);
