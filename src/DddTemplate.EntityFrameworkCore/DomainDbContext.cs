using DddTemplate.Domain;
using DddTemplate.EntityFrameworkCore.Conventions;
using DddTemplate.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.EntityFrameworkCore;

/// <summary>
/// The persistence rules every domain model follows, kept apart from <see cref="AppDbContext"/>'s own entity types
/// so they hold for any context built on it: domain-assigned keys (<see cref="DomainAssignedKeyConvention"/>),
/// aggregate versions as concurrency tokens (<see cref="AggregateVersionConvention"/>) advanced on every save that
/// changes an aggregate, and provider failures translated into domain exceptions on every <c>SaveChanges</c>
/// overload.
/// </summary>
public abstract class DomainDbContext(DbContextOptions options) : DbContext(options)
{
    // SaveChanges() and SaveChangesAsync(CancellationToken) delegate to these two overloads, so all four paths
    // advance versions and translate failures.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ChangeTracker.AdvanceAggregateVersions();

        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateException exception) when (exception.ToDomainException() is { } domainException)
        {
            throw domainException;
        }
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ChangeTracker.AdvanceAggregateVersions();

        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.ToDomainException() is { } domainException)
        {
            throw domainException;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Conventions.Add(_ => new DomainAssignedKeyConvention());
        configurationBuilder.Conventions.Add(_ => new AggregateVersionConvention());
    }
}
