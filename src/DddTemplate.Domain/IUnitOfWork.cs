namespace DddTemplate.Domain;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards staged changes so a use case can retry after a concurrency conflict. The next
    /// read observes the state committed by the concurrent request.
    /// </summary>
    void Reset();

}
