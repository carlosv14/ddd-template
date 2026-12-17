using DddTemplate.Api.Extensions;
using DddTemplate.Api.Hosting;
using DddTemplate.Application.DependencyInjection;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using Microsoft.AspNetCore.HttpOverrides;

namespace DddTemplate.Api;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<UniqueConstraintViolationExceptionHandler>();
        builder.Services.AddOpenApi();
        builder.Services.AddApplication();
        builder.Services.AddEntityFrameworkCore(builder.Configuration);
        builder.Services.AddHostedService<DatabaseInitializationHostedService>();
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>();

        // Runs behind a TLS-terminating reverse proxy (e.g. Caddy) in production: trust its
        // X-Forwarded-For/Proto so the request scheme and client IP are the original ones. The host
        // port must only be reachable through the proxy, since any caller could otherwise set these headers.
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        var app = builder.Build();

        app.UseForwardedHeaders();
        app.UseExceptionHandler();
#if (IsReactHost)
        app.UseSpaStaticFiles();
#endif

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapHealthChecks("/health");
#if (IsReactHost)
        app.MapSpaFallback();
#endif

        app.Run();
    }
}
