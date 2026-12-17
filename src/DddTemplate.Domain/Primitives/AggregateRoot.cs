namespace DddTemplate.Domain.Primitives;

/// <summary>
/// The consistency boundary of a cluster of entities and value objects, loaded and saved as a whole.
/// </summary>
public abstract class AggregateRoot : Entity
{
    protected AggregateRoot()
    {
    }

    /// <inheritdoc cref="Entity(Guid)"/>
    protected AggregateRoot(Guid id)
        : base(id)
    {
    }

    /// <summary>
    /// The optimistic concurrency version: <c>0</c> until the aggregate is first saved, then advanced by
    /// persistence on every save that changes the aggregate, its owned entities, or its owned collections. A save
    /// based on a stale version fails with <see cref="ConcurrencyConflictException"/>. Compare it with a version a
    /// client read earlier (for example an <c>If-Match</c> header) to reject edits made against stale data.
    /// </summary>
    public long Version { get; private set; }
}
