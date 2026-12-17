using DddTemplate.Domain.Primitives;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.IntegrationTests.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Data;

[Collection(DataCollection.Name)]
public sealed class DomainAssignedKeyTests : IAsyncDisposable
{
    private readonly DataFixture _fixture;
    private readonly AsyncServiceScope _scope;

    public DomainAssignedKeyTests(DataFixture fixture)
    {
        _fixture = fixture;
        _scope = fixture.Services.CreateAsyncScope();
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public void EntityKeysAreNeverGeneratedByEfCoreOrTheDatabase()
    {
        var model = _scope.ServiceProvider.GetRequiredService<ProbeDbContext>().Model;

        var entityTypes = model.GetEntityTypes()
            .Where(entityType => typeof(Entity).IsAssignableFrom(entityType.ClrType))
            .ToList();

        Assert.Equal(2, entityTypes.Count);
        Assert.All(entityTypes, entityType =>
            Assert.Equal(ValueGenerated.Never, entityType.FindProperty(nameof(Entity.Id))!.ValueGenerated));
    }

    [Fact]
    public void AggregateVersionIsTheConcurrencyToken()
    {
        var model = _scope.ServiceProvider.GetRequiredService<ProbeDbContext>().Model;

        var version = model.FindEntityType(typeof(ProbeAggregate))!.FindProperty(nameof(AggregateRoot.Version))!;

        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.Never, version.ValueGenerated);
    }

    [Fact]
    public void AppDbContextAppliesTheDomainConventionsToEveryEntity()
    {
        var model = _scope.ServiceProvider.GetRequiredService<AppDbContext>().Model;

        foreach (var entityType in model.GetEntityTypes())
        {
            if (typeof(Entity).IsAssignableFrom(entityType.ClrType))
            {
                Assert.Equal(ValueGenerated.Never, entityType.FindProperty(nameof(Entity.Id))!.ValueGenerated);
            }

            if (typeof(AggregateRoot).IsAssignableFrom(entityType.ClrType))
            {
                Assert.True(entityType.FindProperty(nameof(AggregateRoot.Version))!.IsConcurrencyToken);
            }
        }
    }

    [Fact]
    public async Task SavedEntitiesKeepTheVersion7IdentitiesTheDomainAssigned()
    {
        var aggregate = ProbeAggregate.CreateUnique();
        var line = aggregate.AddLine("line");
        var dbContext = _scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        dbContext.ProbeAggregates.Add(aggregate);
        var assignedAggregateId = aggregate.Id;
        var assignedLineId = line.Id;

        await dbContext.SaveChangesAsync(CancellationToken);

        await using var readScope = _fixture.Services.CreateAsyncScope();
        var saved = await readScope.ServiceProvider.GetRequiredService<ProbeDbContext>().ProbeAggregates
            .AsNoTracking()
            .SingleAsync(probe => probe.Id == assignedAggregateId, CancellationToken);
        Assert.Equal(7, saved.Id.Version);
        Assert.Equal(assignedLineId, Assert.Single(saved.Lines).Id);
        Assert.Equal(7, saved.Lines[0].Id.Version);
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}
