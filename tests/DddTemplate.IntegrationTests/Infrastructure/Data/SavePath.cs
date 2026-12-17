namespace DddTemplate.IntegrationTests.Infrastructure.Data;

/// <summary>The four public <c>SaveChanges</c> overloads of a <c>DbContext</c>.</summary>
public enum SavePath
{
    SaveChanges,
    SaveChangesAcceptingChanges,
    SaveChangesAsync,
    SaveChangesAsyncAcceptingChanges
}
