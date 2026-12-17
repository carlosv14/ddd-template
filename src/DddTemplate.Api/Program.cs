#if (IsReactHost)
using DddTemplate.Api.Extensions;
#endif
using DddTemplate.Application.DependencyInjection;
using DddTemplate.AspNetCore.DependencyInjection;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using DddTemplate.ServiceDefaults;

namespace DddTemplate.Api;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddApiErrorHandling();
        builder.Services.AddOpenApi();
        builder.Services.AddApplication();
        builder.Services.AddEntityFrameworkCore(builder.Configuration);
        builder.Services.AddDatabaseHosting();

        var app = builder.Build();

        // Trusts X-Forwarded-For/Proto only from the proxies configured under ForwardedHeaders (loopback by default).
        app.UseForwardedHeaders();
        app.UseExceptionHandler();
#if (IsReactHost)
        app.UseSpaStaticFiles();
#endif

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapDefaultEndpoints();
#if (IsReactHost)
        app.MapSpaFallback();
#endif

        app.Run();
    }
}
