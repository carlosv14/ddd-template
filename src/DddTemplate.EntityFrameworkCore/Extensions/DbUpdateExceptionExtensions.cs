#if (IsPostgres)
using Npgsql;
#else
using Microsoft.Data.Sqlite;
#endif
using DddTemplate.Domain;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.EntityFrameworkCore.Extensions;

internal static class DbUpdateExceptionExtensions
{
#if (IsPostgres)
    /// <summary>PostgreSQL SQLSTATE <c>unique_violation</c>.</summary>
    private const string UniqueViolationSqlState = PostgresErrorCodes.UniqueViolation;
#else
    /// <summary>SQLite extended result code <c>SQLITE_CONSTRAINT_UNIQUE</c>.</summary>
    private const int SqliteConstraintUniqueExtendedErrorCode = 2067;

    /// <summary>SQLite extended result code <c>SQLITE_CONSTRAINT_PRIMARYKEY</c>.</summary>
    private const int SqliteConstraintPrimaryKeyExtendedErrorCode = 1555;
#endif

    /// <summary>
    /// Translates a save failure the domain can act on into its domain-level exception, so
    /// <see cref="DomainDbContext"/> can rethrow it from every <c>SaveChanges</c> overload; returns <see langword="null"/>
    /// for any other failure, which then propagates unchanged.
    /// </summary>
    internal static Exception? ToDomainException(this DbUpdateException exception) => exception switch
    {
        DbUpdateConcurrencyException => new ConcurrencyConflictException(exception),
        _ when exception.IsUniqueConstraintViolation() => new UniqueConstraintViolationException(exception),
        _ => null
    };

    /// <summary>
    /// Recognizes the provider error raised when a unique index or primary key rejects a write.
    /// </summary>
    internal static bool IsUniqueConstraintViolation(this DbUpdateException exception) =>
#if (IsPostgres)
        exception.InnerException is PostgresException { SqlState: UniqueViolationSqlState };
#else
        exception.InnerException is SqliteException
        {
            SqliteExtendedErrorCode: SqliteConstraintUniqueExtendedErrorCode or SqliteConstraintPrimaryKeyExtendedErrorCode
        };
#endif
}
