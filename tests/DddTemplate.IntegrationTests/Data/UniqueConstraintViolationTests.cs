using System.Data.Common;
using DddTemplate.EntityFrameworkCore;
using DddTemplate.EntityFrameworkCore.Extensions;
using DddTemplate.IntegrationTests.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Data;

/// <summary>
/// Drives real constraint failures through the configured provider, so the error codes that
/// <see cref="AppDbContext.SaveChangesAsync(CancellationToken)"/> translates into
/// <c>UniqueConstraintViolationException</c> are checked against the database rather than assumed.
/// </summary>
[Collection(DataCollection.Name)]
public sealed class UniqueConstraintViolationTests : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;
    private readonly AppDbContext _dbContext;

    public UniqueConstraintViolationTests(DataFixture fixture)
    {
        _scope = fixture.Services.CreateAsyncScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    [Fact]
    public async Task DuplicateUniqueIndexValueIsRecognizedAsUniqueConstraintViolation()
    {
        await CreateProbeTableAsync();
        await InsertAsync(id: 1, code: "duplicate");

        var exception = await CaptureWriteFailureAsync(() => InsertAsync(id: 2, code: "duplicate"));

        Assert.True(exception.IsUniqueConstraintViolation());
    }

    [Fact]
    public async Task DuplicatePrimaryKeyIsRecognizedAsUniqueConstraintViolation()
    {
        await CreateProbeTableAsync();
        await InsertAsync(id: 1, code: "first");

        var exception = await CaptureWriteFailureAsync(() => InsertAsync(id: 1, code: "second"));

        Assert.True(exception.IsUniqueConstraintViolation());
    }

    [Fact]
    public async Task NotNullViolationIsNotMistakenForUniqueConstraintViolation()
    {
        await CreateProbeTableAsync();

        var exception = await CaptureWriteFailureAsync(InsertWithoutCodeAsync);

        Assert.False(exception.IsUniqueConstraintViolation());
    }

    public async ValueTask DisposeAsync()
    {
        await _dbContext.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS uniqueness_probe");
        await _scope.DisposeAsync();
    }

    // Tests in a collection run one at a time, so one probe table name is safe; each test drops it on dispose.
    private Task CreateProbeTableAsync() =>
        _dbContext.Database.ExecuteSqlRawAsync(
            "CREATE TABLE uniqueness_probe (id INTEGER PRIMARY KEY, code TEXT NOT NULL UNIQUE)",
            TestContext.Current.CancellationToken);

    private Task InsertAsync(int id, string code) =>
        _dbContext.Database.ExecuteSqlRawAsync(
            "INSERT INTO uniqueness_probe (id, code) VALUES ({0}, {1})",
            [id, code],
            TestContext.Current.CancellationToken);

    private Task InsertWithoutCodeAsync() =>
        _dbContext.Database.ExecuteSqlRawAsync(
            "INSERT INTO uniqueness_probe (id, code) VALUES (1, NULL)",
            TestContext.Current.CancellationToken);

    /// <summary>
    /// Raw SQL surfaces the provider exception directly; SaveChanges wraps the same exception in a
    /// <see cref="DbUpdateException"/>, which is the shape the translation inspects.
    /// </summary>
    private static async Task<DbUpdateException> CaptureWriteFailureAsync(Func<Task> write)
    {
        var providerException = await Assert.ThrowsAnyAsync<DbException>(write);
        return new DbUpdateException("Saving changes failed.", providerException);
    }
}
