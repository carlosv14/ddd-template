using Microsoft.Data.Sqlite;

namespace DddTemplate.AspNetCore.Hosting;

internal static class SqliteDatabasePathResolver
{
    /// <summary>
    /// Returns the absolute directory holding the SQLite database file named by <paramref name="connectionString"/>,
    /// or <c>null</c> for an in-memory or missing data source.
    /// </summary>
    internal static string? GetDatabaseDirectory(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        if (string.IsNullOrWhiteSpace(dataSource) ||
            string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Path.GetDirectoryName(Path.GetFullPath(dataSource));
    }
}
