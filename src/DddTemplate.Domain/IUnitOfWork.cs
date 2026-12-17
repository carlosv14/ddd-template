namespace DddTemplate.Domain;

public interface IUnitOfWork
{
    /// <summary>
    /// Commits every staged change in one transaction.
    /// </summary>
    /// <exception cref="ConcurrencyConflictException">
    /// An aggregate being saved was changed or deleted by another request since it was loaded.
    /// </exception>
    /// <exception cref="UniqueConstraintViolationException">
    /// A unique index or primary key rejected a write.
    /// </exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards every staged change and forgets every loaded aggregate. Call it after
    /// <see cref="SaveChangesAsync"/> throws <see cref="ConcurrencyConflictException"/> (or
    /// <see cref="UniqueConstraintViolationException"/>) before retrying the use case: the retry then loads the
    /// aggregate again and observes the state the concurrent request committed.
    /// </summary>
    void Reset();
}
