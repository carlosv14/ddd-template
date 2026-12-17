using DddTemplate.EntityFrameworkCore;
using DddTemplate.IntegrationTests.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Data;

[Collection(DataCollection.Name)]
public sealed class AppDbContextTests : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;
    private readonly AppDbContext _dbContext;

    public AppDbContextTests(DataFixture fixture)
    {
        _scope = fixture.Services.CreateAsyncScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    [Fact]
    public async Task AppDbContextCanConnectToDatabase()
    {
        var canConnect = await _dbContext.Database.CanConnectAsync(TestContext.Current.CancellationToken);

        Assert.True(canConnect);
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}
