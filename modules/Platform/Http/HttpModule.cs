using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;

[assembly: ModuleTier(Tier.Platform)]

namespace Platform.Http;

/// <summary>The HTTP conventions of every host: hostnames, closed endpoints, ProblemDetails, one OpenAPI document per app.</summary>
internal sealed class HttpModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        // The migration worker and the module tests build a host with no web server. They need none of this.
        if (builder is not WebApplicationBuilder)
        {
            return;
        }

        builder.Services.AddSingleton<AppHostnames>();

        // Expected failures and validation errors come back as ProblemDetails.
        builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = Problems.UseJsonFieldNames);
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

        // Endpoints are closed by default. A public endpoint says so with AllowAnonymous.
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

        // A number is a number. The default also accepts strings, and every generated client would then say so.
        builder.Services.ConfigureHttpJsonOptions(
            options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

        builder.Services.AddAntiforgery(options => options.HeaderName = AntiforgeryTokens.HeaderName);
        builder.Services.AddHttpForwarder();

        // One OpenAPI document per app, named after the app.
        foreach (var app in builder.Modules().InTier(Tier.Experience))
        {
            var document = OpenApiDocuments.NameOf(app.ShortName);

            builder.Services.AddOpenApi(document, options =>
            {
                options.ShouldInclude = description => description.GroupName == document;
                options.AddOperationTransformer<OperationIdTransformer>();
            });
        }
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
