using DddTemplate.Domain;
using DddTemplate.IntegrationTests.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Data;

/// <summary>
/// Shows that <c>DomainDbContext</c> translates provider save failures into domain exceptions on every
/// <c>SaveChanges</c> overload, not only the one <c>IUnitOfWork</c> exposes.
/// </summary>
[Collection(DataCollection.Name)]
public sealed class SaveChangesTranslationTests : IAsyncDisposable
{
    private readonly DataFixture _fixture;
    private readonly AsyncServiceScope _scope;
    private readonly ProbeDbContext _dbContext;

    public SaveChangesTranslationTests(DataFixture fixture)
    {
        _fixture = fixture;
        _scope = fixture.Services.CreateAsyncScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<ProbeDbContext>();
    }

    public static TheoryData<SavePath> SavePaths => new(Enum.GetValues<SavePath>());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [MemberData(nameof(SavePaths))]
    public async Task StaleWriteRaisesConcurrencyConflictOnEverySavePath(SavePath path)
    {
        var existing = ProbeAggregate.CreateUnique();
        _dbContext.ProbeAggregates.Add(existing);
        await _dbContext.SaveChangesAsync(CancellationToken);

        await using (var otherScope = _fixture.Services.CreateAsyncScope())
        {
            var other = otherScope.ServiceProvider.GetRequiredService<ProbeDbContext>();
            var otherCopy = await other.ProbeAggregates.SingleAsync(probe => probe.Id == existing.Id, CancellationToken);
            otherCopy.Rename("concurrent");
            await other.SaveChangesAsync(CancellationToken);
        }

        existing.Rename("stale");

        var exception = await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => _dbContext.SaveAsync(path, CancellationToken));
        Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
    }

    [Theory]
    [MemberData(nameof(SavePaths))]
    public async Task DuplicateUniqueValueRaisesUniqueConstraintViolationOnEverySavePath(SavePath path)
    {
        var existing = ProbeAggregate.CreateUnique();
        _dbContext.ProbeAggregates.Add(existing);
        await _dbContext.SaveChangesAsync(CancellationToken);

        _dbContext.ProbeAggregates.Add(new ProbeAggregate(existing.Code));

        var exception = await Assert.ThrowsAsync<UniqueConstraintViolationException>(
            () => _dbContext.SaveAsync(path, CancellationToken));
        Assert.IsType<DbUpdateException>(exception.InnerException);
    }

    [Theory]
    [MemberData(nameof(SavePaths))]
    public async Task OtherSaveFailurePropagatesUntranslatedOnEverySavePath(SavePath path)
    {
        _dbContext.ProbeAggregates.Add(new ProbeAggregate(code: null!));

        await Assert.ThrowsAsync<DbUpdateException>(() => _dbContext.SaveAsync(path, CancellationToken));
    }

    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}
