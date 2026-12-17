using DddTemplate.Application.DependencyInjection;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.DependencyInjection;
using DddTemplate.IntegrationTests.Infrastructure.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Infrastructure.Application;

public sealed class ApplicationFixture : IAsyncLifetime
{
    /// <summary>The fixed instant application services read as "now" through <see cref="TimeProvider"/>.</summary>
    internal static readonly DateTimeOffset UtcNow = new(2099, 6, 18, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();
    private ServiceProvider? _serviceProvider;

    public IServiceProvider Services => _serviceProvider
        ?? throw new InvalidOperationException("ApplicationFixture has not been initialized.");

    /// <summary>
    /// The clock shared by every test in the collection. A test that advances it moves "now" for the tests
    /// after it, so prefer asserting against <see cref="UtcNow"/> plus an offset over advancing.
    /// </summary>
    internal MutableTimeProvider Clock { get; } = new(UtcNow);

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
        services.AddSingleton<TimeProvider>(Clock);
        services.AddApplication();
        services.AddEntityFrameworkCore(configuration);
        _serviceProvider = services.BuildServiceProvider();

        await using var scope = _serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await TestDatabase.InitializeSchemaAsync(dbContext);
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
