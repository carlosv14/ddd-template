using DddTemplate.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
#if (IsPostgres)
using Testcontainers.PostgreSql;
#else
using Microsoft.Data.Sqlite;
#endif

namespace DddTemplate.IntegrationTests.Infrastructure.Common;

internal sealed class TestDatabase : IAsyncDisposable
{
#if (IsPostgres)
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
#else
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"dddtemplate-tests-{Guid.NewGuid():N}.db");
#endif

    public string ConnectionString
    {
        get
        {
#if (IsPostgres)
            return _container.GetConnectionString();
#else
            return $"Data Source={_databasePath}";
#endif
        }
    }

    public async ValueTask StartAsync(CancellationToken cancellationToken = default)
    {
#if (IsPostgres)
        await _container.StartAsync(cancellationToken);
#else
        await ValueTask.CompletedTask;
#endif
    }

    public static async Task InitializeSchemaAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.GetMigrations().Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }
    }

    public async ValueTask DisposeAsync()
    {
#if (IsPostgres)
        await _container.DisposeAsync();
#else
        SqliteConnection.ClearAllPools();

        foreach (var suffix in new[] { string.Empty, "-shm", "-wal" })
        {
            var path = _databasePath + suffix;
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        await ValueTask.CompletedTask;
#endif
    }
}
