using DddTemplate.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.Api.Hosting;

/// <summary>
/// Applies pending EF Core migrations before the host starts serving requests, so a fresh deployment
/// (or a new container volume) comes up with the current schema without a separate migration step.
/// </summary>
internal sealed class DatabaseInitializationHostedService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
#if (IsSqlite)
        EnsureDatabaseDirectoryExists(dbContext.Database.GetConnectionString());
#endif
        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
#if (IsSqlite)

    private static void EnsureDatabaseDirectoryExists(string? connectionString)
    {
        var directory = SqliteDatabasePathResolver.GetDatabaseDirectory(connectionString);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
#endif
}
