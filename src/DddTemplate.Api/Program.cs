using DddTemplate.Api.Extensions;
using DddTemplate.Api.Hosting;
using DddTemplate.Application.DependencyInjection;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.DependencyInjection;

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

        var app = builder.Build();

        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapHealthChecks("/health");

        app.Run();
    }
}
