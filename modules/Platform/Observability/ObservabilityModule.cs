using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Platform.Kernel;

[assembly: ModuleTier(Tier.Platform)]

namespace Platform.Observability;

/// <summary>
/// The link to Aspire's ServiceDefaults: telemetry, health checks and HTTP resilience,
/// plus the tracing and metric names of the libraries the template uses.
/// </summary>
internal sealed class ObservabilityModule : IModule
{
    public void Register(IHostApplicationBuilder builder)
    {
        builder.AddServiceDefaults();

        builder.Services.AddOpenTelemetry()
            .WithTracing(tracing => tracing.AddSource("Wolverine").AddSource("Npgsql"))
            .WithMetrics(metrics => metrics.AddMeter("Wolverine:*").AddMeter("Npgsql"));
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        if (app is WebApplication web)
        {
            web.MapDefaultEndpoints();
        }
    }
}
