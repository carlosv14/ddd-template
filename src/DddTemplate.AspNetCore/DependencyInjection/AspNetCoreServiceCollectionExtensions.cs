using DddTemplate.AspNetCore.ExceptionHandling;
using DddTemplate.AspNetCore.Hosting;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.ServiceDefaults;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
#if (IsPostgres)
using OpenTelemetry.Trace;
#endif

namespace DddTemplate.AspNetCore.DependencyInjection;

public static class AspNetCoreServiceCollectionExtensions
{
    /// <summary>
    /// Makes every <c>/api</c> failure a <c>ProblemDetails</c> with an <c>errors</c> array: exception handler
    /// backstops answer known infrastructure exceptions, and any other exception becomes a 500 with
    /// <c>errors: [{ code: "internal_error" }]</c>. The host still decides where <c>UseExceptionHandler()</c> runs.
    /// </summary>
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            var customize = options.CustomizeProblemDetails;
            options.CustomizeProblemDetails = context =>
            {
                customize?.Invoke(context);
                UnhandledExceptionProblemDetails.Apply(context);
            };
        });

        // Backstops run in registration order; the first to return true answers the request.
        services.AddExceptionHandler<UniqueConstraintViolationExceptionHandler>();
        services.AddExceptionHandler<ConcurrencyConflictExceptionHandler>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations before the host serves requests, reports the database on the readiness probe,
    /// and adds the database client's own telemetry to OpenTelemetry.
    /// </summary>
    public static IServiceCollection AddDatabaseHosting(this IServiceCollection services)
    {
        services.AddHostedService<DatabaseInitializationHostedService>();
        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>(tags: [HealthCheckTags.Ready]);

        // EF Core 10 emits metrics but no traces of its own. Npgsql emits both; Microsoft.Data.Sqlite emits neither.
        services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter("Microsoft.EntityFrameworkCore"));
#if (IsPostgres)
        services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter("Npgsql"));
        services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddSource("Npgsql"));
#endif

        return services;
    }
}
