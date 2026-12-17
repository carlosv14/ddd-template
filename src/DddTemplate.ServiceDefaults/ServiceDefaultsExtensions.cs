using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace DddTemplate.ServiceDefaults;

/// <summary>
/// Cross-cutting host defaults shared by every service in the solution (the .NET Aspire ServiceDefaults
/// convention): OpenTelemetry logs, metrics and traces, liveness and readiness probes, and forwarded headers
/// from a trusted reverse proxy. App-agnostic: it knows nothing about this solution's layers.
/// </summary>
public static class ServiceDefaultsExtensions
{
    private const string HealthPathPrefix = "/health";
    private const string LivenessPath = "/health/live";
    private const string ReadinessPath = "/health/ready";
    private const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private const string ServiceNameKey = "OTEL_SERVICE_NAME";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();
        builder.AddDefaultHealthChecks();
        builder.Services.AddSingleton<IConfigureOptions<ForwardedHeadersOptions>, ForwardedHeadersOptionsSetup>();

        return builder;
    }

    /// <summary>
    /// Maps <c>/health/live</c> (the process answers; no dependencies) and <c>/health/ready</c> (every check
    /// tagged <see cref="HealthCheckTags.Ready"/>). Both are mapped in every environment because container,
    /// orchestrator and reverse proxy health checks call them; they report only a status, never check details.
    /// </summary>
    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        app.MapHealthChecks(LivenessPath, new HealthCheckOptions
        {
            Predicate = static registration => registration.Tags.Contains(HealthCheckTags.Live)
        });

        app.MapHealthChecks(ReadinessPath, new HealthCheckOptions
        {
            Predicate = static registration => registration.Tags.Contains(HealthCheckTags.Ready)
        });

        return app;
    }

    private static void ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var openTelemetry = builder.Services.AddOpenTelemetry();

        // OTEL_SERVICE_NAME (set by an orchestrator such as the Aspire AppHost) wins; otherwise the app names itself.
        if (string.IsNullOrWhiteSpace(builder.Configuration[ServiceNameKey]))
        {
            openTelemetry.ConfigureResource(resource => resource.AddService(builder.Environment.ApplicationName));
        }

        openTelemetry
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(builder.Environment.ApplicationName)
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = static context => !IsHealthProbe(context))
                .AddHttpClientInstrumentation());

        // Export only where a collector is configured (the Aspire dashboard sets this), so a bare deployment
        // does not keep failing to reach localhost:4317.
        if (!string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointKey]))
        {
            openTelemetry.UseOtlpExporter();
        }
    }

    private static void AddDefaultHealthChecks(this IHostApplicationBuilder builder) =>
        builder.Services.AddHealthChecks()
            .AddCheck("self", static () => HealthCheckResult.Healthy(), [HealthCheckTags.Live]);

    private static bool IsHealthProbe(HttpContext context) =>
        context.Request.Path.StartsWithSegments(HealthPathPrefix, StringComparison.OrdinalIgnoreCase);
}
