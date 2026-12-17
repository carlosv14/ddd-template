using Microsoft.EntityFrameworkCore;

namespace DddTemplate.EntityFrameworkCore.Extensions;

internal static class DbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Points a context at the template's database provider with its naming conventions. Every context of the
    /// solution, including test-only ones, configures its provider here so they all behave alike.
    /// </summary>
    internal static DbContextOptionsBuilder UseConfiguredDatabase(
        this DbContextOptionsBuilder options,
        string connectionString) =>
#if (IsPostgres)
        options.UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
#else
        options.UseSqlite(connectionString);
#endif
}
