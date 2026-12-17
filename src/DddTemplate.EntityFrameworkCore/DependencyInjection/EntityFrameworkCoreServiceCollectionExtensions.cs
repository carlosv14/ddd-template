using DddTemplate.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DddTemplate.EntityFrameworkCore.DependencyInjection;

public static class EntityFrameworkCoreServiceCollectionExtensions
{
    public static IServiceCollection AddEntityFrameworkCore(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection")
    {
        var connectionString = configuration.GetConnectionString(connectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{connectionStringName}' is missing or empty. " +
                $"Configure it via user secrets (dotnet user-secrets set \"ConnectionStrings:{connectionStringName}\" \"...\") " +
                $"or the environment variable ConnectionStrings__{connectionStringName}.");
        }

        services.AddDbContext<AppDbContext>(options =>
        {
#if (IsPostgres)
            options.UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention();
#else
            options.UseSqlite(connectionString);
#endif
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        return services;
    }
}
