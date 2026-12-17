using DddTemplate.Application.DependencyInjection;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using DddTemplate.Web.Api;
using DddTemplate.Web.ApiClients;
using DddTemplate.Web.Components;
using DddTemplate.Web.Hosting;
using Microsoft.AspNetCore.HttpOverrides;

namespace DddTemplate.Web;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<UniqueConstraintViolationExceptionHandler>();
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        builder.Services.AddApplication();
        builder.Services.AddEntityFrameworkCore(builder.Configuration);
        builder.Services.AddHostedService<DatabaseInitializationHostedService>();
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>();
        builder.Services.AddApiClients(builder.Configuration);

        // Runs behind a TLS-terminating reverse proxy (e.g. Caddy) in production: trust its
        // X-Forwarded-For/Proto so HSTS, HTTPS redirection, and the client IP see the original request. The host
        // port must only be reachable through the proxy, since any caller could otherwise set these headers.
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        var app = builder.Build();

        app.UseForwardedHeaders();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
            app.UseHsts();
        }

        app.UseWhen(
            context => !context.Request.Path.StartsWithSegments("/api"),
            branch => branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
        app.UseRouting();
        app.UseHttpsRedirection();
        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.MapApi();
        app.MapHealthChecks("/health");

        app.Run();
    }
}
