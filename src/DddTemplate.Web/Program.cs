using DddTemplate.Application.DependencyInjection;
using DddTemplate.AspNetCore.DependencyInjection;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using DddTemplate.ServiceDefaults;
using DddTemplate.Web.Api;
using DddTemplate.Web.ApiClients;
using DddTemplate.Web.Components;

namespace DddTemplate.Web;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddApiErrorHandling();
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        builder.Services.AddApplication();
        builder.Services.AddEntityFrameworkCore(builder.Configuration);
        builder.Services.AddDatabaseHosting();
        builder.Services.AddApiClients(builder.Configuration);

        var app = builder.Build();

        // Trusts X-Forwarded-For/Proto only from the proxies configured under ForwardedHeaders (loopback by default).
        app.UseForwardedHeaders();

        // /api answers every failure with ProblemDetails in every environment; pages get the /Error page.
        app.UseWhen(
            static context => IsApiRequest(context),
            static api => api.UseExceptionHandler());

        if (!app.Environment.IsDevelopment())
        {
            app.UseWhen(
                static context => !IsApiRequest(context),
                static pages => pages.UseExceptionHandler("/Error", createScopeForErrors: true));
            app.UseHsts();
        }

        app.UseWhen(
            static context => !IsApiRequest(context),
            static pages => pages.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
        app.UseRouting();
        app.UseHttpsRedirection();
        app.UseAntiforgery();

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.MapApi();
        app.MapDefaultEndpoints();

        app.Run();
    }

    private static bool IsApiRequest(HttpContext context) => context.Request.Path.StartsWithSegments("/api");
}
