using DddTemplate.Application.DependencyInjection;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using DddTemplate.Web.Api;
using DddTemplate.Web.ApiClients;
using DddTemplate.Web.Components;
using DddTemplate.Web.Hosting;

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

        var app = builder.Build();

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
