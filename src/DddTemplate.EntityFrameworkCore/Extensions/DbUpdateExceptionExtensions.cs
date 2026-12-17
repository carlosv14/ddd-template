#if (IsPostgres)
using Npgsql;
#else
using Microsoft.Data.Sqlite;
#endif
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
    /// Recognizes the provider error raised when a unique index or primary key rejects a write, so
    /// <see cref="AppDbContext.SaveChangesAsync(CancellationToken)"/> can surface it as a domain-level exception.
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
