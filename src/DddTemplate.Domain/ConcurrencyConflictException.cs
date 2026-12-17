namespace DddTemplate.Domain;

/// <summary>
/// Raised by <see cref="IUnitOfWork.SaveChangesAsync"/> when an aggregate changed or was deleted by another request
/// after this one loaded it (its <see cref="Primitives.AggregateRoot.Version"/> no longer matches). Application
/// services catch it, call <see cref="IUnitOfWork.Reset"/>, and either retry the use case or map it to a Conflict
/// result.
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The data was changed by another request after it was loaded.", innerException);
