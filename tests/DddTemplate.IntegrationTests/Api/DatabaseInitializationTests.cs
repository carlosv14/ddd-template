#if (IsBlazorHost)
using DddTemplate.Web.Hosting;
#else
using DddTemplate.Api.Hosting;
#endif
using DddTemplate.IntegrationTests.Infrastructure.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public sealed class DatabaseInitializationTests(HostFactory factory)
{
    [Fact]
    public async Task HostCreatesTheSqliteDirectoryAndDatabaseAtStartup()
    {
        var root = Path.Combine(Path.GetTempPath(), $"dddtemplate-init-{Guid.NewGuid():N}");
        var databasePath = Path.Combine(root, "nested", "app.db");

        try
        {
            await using (var host = factory.WithWebHostBuilder(builder =>
                builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={databasePath}")))
            {
                _ = host.Services;

                Assert.True(File.Exists(databasePath));
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Data Source=:memory:")]
    public void InMemoryOrMissingDataSourceHasNoDatabaseDirectory(string? connectionString)
    {
        Assert.Null(SqliteDatabasePathResolver.GetDatabaseDirectory(connectionString));
    }

    [Fact]
    public void RelativeDataSourceResolvesToAnAbsoluteDirectory()
    {
        var directory = SqliteDatabasePathResolver.GetDatabaseDirectory("Data Source=data/app.db");

        Assert.Equal(Path.GetFullPath("data"), directory);
    }
}
