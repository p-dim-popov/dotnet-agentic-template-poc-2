using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Platform.Http;

/// <summary>
/// One HTTP endpoint, in one file, in the REPR style: request, endpoint, response.
/// The app finds every implementation in its assembly, so a new endpoint needs no edit anywhere else.
/// The OpenAPI operation id is the class name without "Endpoint", which is the name of the slice folder.
/// </summary>
public interface IEndpoint
{
    static abstract RouteHandlerBuilder Map(AppRoutes routes);
}

/// <summary>The route groups of one app. An endpoint maps a relative path on one of them.</summary>
public sealed record AppRoutes(RouteGroupBuilder Api, RouteGroupBuilder Bff);
