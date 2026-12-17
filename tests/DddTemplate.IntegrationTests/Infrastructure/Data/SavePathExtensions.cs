using Microsoft.EntityFrameworkCore;

namespace DddTemplate.IntegrationTests.Infrastructure.Data;

internal static class SavePathExtensions
{
    /// <summary>Saves through the given overload, so one test can cover every <c>SaveChanges</c> path.</summary>
    internal static async Task SaveAsync(this DbContext context, SavePath path, CancellationToken cancellationToken)
    {
        switch (path)
        {
            case SavePath.SaveChanges:
                context.SaveChanges();
                break;
            case SavePath.SaveChangesAcceptingChanges:
                context.SaveChanges(acceptAllChangesOnSuccess: true);
                break;
            case SavePath.SaveChangesAsync:
                await context.SaveChangesAsync(cancellationToken);
                break;
            case SavePath.SaveChangesAsyncAcceptingChanges:
                await context.SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(path), path, null);
        }
    }
}
