using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using DddTemplate.EntityFrameworkCore.Extensions;
using DddTemplate.IntegrationTests.Infrastructure.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Infrastructure.Data;

public sealed class DataFixture : IAsyncLifetime
{
    private readonly TestDatabase _database = new();
    private ServiceProvider? _serviceProvider;

    public IServiceProvider Services => _serviceProvider
        ?? throw new InvalidOperationException("DataFixture has not been initialized.");

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddEntityFrameworkCore(configuration);
        services.AddDbContext<ProbeDbContext>(options => options.UseConfiguredDatabase(_database.ConnectionString));
        _serviceProvider = services.BuildServiceProvider();

        await using var scope = _serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await TestDatabase.InitializeSchemaAsync(dbContext);

        // CreateTablesAsync skips the "database already has tables" check that EnsureCreatedAsync makes, so the
        // probe tables join the ones AppDbContext created.
        var probeDbContext = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        await probeDbContext.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_serviceProvider is not null)
        {
            await _serviceProvider.DisposeAsync();
        }

        await _database.DisposeAsync();
    }
}
