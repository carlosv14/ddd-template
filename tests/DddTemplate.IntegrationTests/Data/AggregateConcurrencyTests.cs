using DddTemplate.Domain;
using DddTemplate.IntegrationTests.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Data;

/// <summary>
/// Drives two writers through the real provider to show that an aggregate's version detects a stale write however
/// the aggregate changed, and that every save that changes an aggregate advances its version exactly once.
/// </summary>
[Collection(DataCollection.Name)]
public sealed class AggregateConcurrencyTests : IAsyncDisposable
{
    private readonly DataFixture _fixture;
    private readonly AsyncServiceScope _scope;
    private readonly ProbeDbContext _dbContext;

    public AggregateConcurrencyTests(DataFixture fixture)
    {
        _fixture = fixture;
        _scope = fixture.Services.CreateAsyncScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StaleRootChangeRaisesConcurrencyConflict()
    {
        var id = await SeedAsync();

        var exception = await RaceAsync(
            id,
            first => first.Rename("first"),
            second => second.Rename("second"));

        Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
        Assert.Equal("first", (await ReadAsync(id)).Name);
    }

    [Fact]
    public async Task StaleOwnedCollectionChangeRaisesConcurrencyConflict()
    {
        var id = await SeedAsync();

        await RaceAsync(
            id,
            first => first.AddLine("first"),
            second => second.AddLine("second"));

        Assert.Equal(
            ["first", "seeded"],
            (await ReadAsync(id)).Lines.Select(line => line.Description).Order());
    }

    [Fact]
    public async Task StaleOwnedValueChangeRaisesConcurrencyConflict()
    {
        var id = await SeedAsync();

        await RaceAsync(
            id,
            first => first.ChangeNote("first"),
            second => second.ChangeNote("second"));

        Assert.Equal("first", (await ReadAsync(id)).Note.Text);
    }

    [Fact]
    public async Task RootChangeBasedOnAStaleOwnedChangeRaisesConcurrencyConflict()
    {
        var id = await SeedAsync();

        await RaceAsync(
            id,
            first => first.AddLine("first"),
            second => second.Rename("second"));

        var committed = await ReadAsync(id);
        Assert.Equal(committed.Code, committed.Name);
        Assert.Equal(2, committed.Lines.Count);
    }

    [Fact]
    public async Task StaleDeleteRaisesConcurrencyConflict()
    {
        var id = await SeedAsync();

        await using var firstScope = _fixture.Services.CreateAsyncScope();
        await using var secondScope = _fixture.Services.CreateAsyncScope();
        var first = firstScope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        var firstCopy = await first.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);
        var secondCopy = await second.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);

        firstCopy.Rename("first");
        await first.SaveChangesAsync(CancellationToken);
        second.ProbeAggregates.Remove(secondCopy);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => second.SaveChangesAsync(CancellationToken));
        Assert.Equal("first", (await ReadAsync(id)).Name);
    }

    [Fact]
    public async Task NewAggregateIsSavedAtVersionZero()
    {
        var aggregate = ProbeAggregate.CreateUnique();
        aggregate.AddLine("line");
        _dbContext.ProbeAggregates.Add(aggregate);

        await _dbContext.SaveChangesAsync(CancellationToken);

        Assert.Equal(0, aggregate.Version);
        Assert.Equal(0, (await ReadAsync(aggregate.Id)).Version);
    }

    [Fact]
    public async Task RootChangeAdvancesTheVersion()
    {
        await AssertChangeAdvancesVersionAsync(aggregate => aggregate.Rename("renamed"));
    }

    [Fact]
    public async Task AddingAnOwnedItemAdvancesTheVersion()
    {
        await AssertChangeAdvancesVersionAsync(aggregate => aggregate.AddLine("added"));
    }

    [Fact]
    public async Task RemovingAnOwnedItemAdvancesTheVersion()
    {
        await AssertChangeAdvancesVersionAsync(aggregate => aggregate.RemoveLine(aggregate.Lines[0].Id));
    }

    [Fact]
    public async Task ChangingAnOwnedValueAdvancesTheVersion()
    {
        await AssertChangeAdvancesVersionAsync(aggregate => aggregate.ChangeNote("changed"));
    }

    [Fact]
    public async Task SeveralChangesInOneSaveAdvanceTheVersionOnce()
    {
        await AssertChangeAdvancesVersionAsync(aggregate =>
        {
            aggregate.Rename("renamed");
            aggregate.ChangeNote("changed");
            aggregate.AddLine("added");
            aggregate.RemoveLine(aggregate.Lines[0].Id);
        });
    }

    [Fact]
    public async Task SaveWithoutChangesLeavesTheVersion()
    {
        var id = await SeedAsync();
        var aggregate = await _dbContext.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);

        var written = await _dbContext.SaveChangesAsync(CancellationToken);

        Assert.Equal(0, written);
        Assert.Equal(0, aggregate.Version);
        Assert.Equal(0, (await ReadAsync(id)).Version);
    }

    [Fact]
    public async Task EverySaveAdvancesTheVersionAgain()
    {
        var id = await SeedAsync();
        var aggregate = await _dbContext.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);

        aggregate.Rename("once");
        await _dbContext.SaveChangesAsync(CancellationToken);
        aggregate.Rename("twice");
        await _dbContext.SaveChangesAsync(CancellationToken);

        Assert.Equal(2, aggregate.Version);
        Assert.Equal(2, (await ReadAsync(id)).Version);
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();

    private async Task AssertChangeAdvancesVersionAsync(Action<ProbeAggregate> change)
    {
        var id = await SeedAsync();
        var aggregate = await _dbContext.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);

        change(aggregate);
        await _dbContext.SaveChangesAsync(CancellationToken);

        Assert.Equal(1, aggregate.Version);
        Assert.Equal(1, (await ReadAsync(id)).Version);
    }

    /// <summary>Saves an aggregate with one owned line through its own context and returns its identity.</summary>
    private async Task<Guid> SeedAsync()
    {
        await using var scope = _fixture.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        var aggregate = ProbeAggregate.CreateUnique();
        aggregate.AddLine("seeded");
        dbContext.ProbeAggregates.Add(aggregate);
        await dbContext.SaveChangesAsync(CancellationToken);
        return aggregate.Id;
    }

    /// <summary>
    /// Loads the aggregate into two contexts, saves the first writer's change, then asserts that the second writer,
    /// still holding the version both loaded, fails with a concurrency conflict.
    /// </summary>
    private async Task<ConcurrencyConflictException> RaceAsync(
        Guid id,
        Action<ProbeAggregate> firstChange,
        Action<ProbeAggregate> secondChange)
    {
        await using var firstScope = _fixture.Services.CreateAsyncScope();
        await using var secondScope = _fixture.Services.CreateAsyncScope();
        var first = firstScope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        var firstCopy = await first.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);
        var secondCopy = await second.ProbeAggregates.SingleAsync(probe => probe.Id == id, CancellationToken);

        firstChange(firstCopy);
        await first.SaveChangesAsync(CancellationToken);
        secondChange(secondCopy);

        return await Assert.ThrowsAsync<ConcurrencyConflictException>(() => second.SaveChangesAsync(CancellationToken));
    }

    /// <summary>Reads the committed state through a fresh context.</summary>
    private async Task<ProbeAggregate> ReadAsync(Guid id)
    {
        await using var scope = _fixture.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
        return await dbContext.ProbeAggregates
            .AsNoTracking()
            .SingleAsync(probe => probe.Id == id, CancellationToken);
    }
}
