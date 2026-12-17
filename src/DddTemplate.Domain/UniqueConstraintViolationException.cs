namespace DddTemplate.Domain;

/// <summary>
/// Raised by <see cref="IUnitOfWork.SaveChangesAsync"/> when a unique index rejects a write, typically because
/// two requests raced past an existence check. Application services map it to a Conflict result.
/// </summary>
public sealed class UniqueConstraintViolationException(Exception innerException)
    : Exception("A unique constraint was violated while saving changes.", innerException);
