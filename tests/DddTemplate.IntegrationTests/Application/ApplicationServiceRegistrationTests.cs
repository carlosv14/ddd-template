using DddTemplate.Domain;
using DddTemplate.IntegrationTests.Infrastructure.Application;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Application;

[Collection(ApplicationCollection.Name)]
public sealed class ApplicationServiceRegistrationTests : IAsyncDisposable
{
    private readonly ApplicationFixture _fixture;
    private readonly AsyncServiceScope _scope;

    public ApplicationServiceRegistrationTests(ApplicationFixture fixture)
    {
        _fixture = fixture;
        _scope = fixture.Services.CreateAsyncScope();
    }

    [Fact]
    public async Task UnitOfWorkResolvesAndSavesWithoutPendingChanges()
    {
        var unitOfWork = _scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var written = await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, written);
    }

    [Fact]
    public void ApplicationServicesReadTheFixtureClock()
    {
        var timeProvider = _scope.ServiceProvider.GetRequiredService<TimeProvider>();

        Assert.Same(_fixture.Clock, timeProvider);
        Assert.Equal(ApplicationFixture.UtcNow, timeProvider.GetUtcNow());
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}
