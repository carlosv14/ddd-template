using DddTemplate.Domain.Primitives;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.EntityFrameworkCore.Repositories;

internal abstract class EfRepositoryBase<TAggregate, TId>(AppDbContext dbContext)
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    protected AppDbContext DbContext { get; } = dbContext;

    protected DbSet<TAggregate> Set => DbContext.Set<TAggregate>();

    protected IQueryable<TAggregate> Query() => Set;

    protected IQueryable<TAggregate> QueryNoTracking() => Set.AsNoTracking();

    /// <summary>
    /// Finds an aggregate root by primary key, loading only the root plus owned or auto-included navigations.
    /// Use <see cref="Query"/> with <c>Include</c> when loading child collections.
    /// </summary>
    protected Task<TAggregate?> FindByIdAsync(
        TId id,
        CancellationToken cancellationToken = default) =>
        Set.FindAsync([id], cancellationToken).AsTask();

    protected void Add(TAggregate aggregate) => Set.Add(aggregate);

    protected void Remove(TAggregate aggregate) => Set.Remove(aggregate);
}
