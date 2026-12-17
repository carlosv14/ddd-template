using DddTemplate.Domain.Primitives;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DddTemplate.EntityFrameworkCore.Extensions;

internal static class AggregateVersioningExtensions
{
    /// <summary>
    /// Advances <see cref="AggregateRoot.Version"/> once on every tracked aggregate the pending save changes: the
    /// root itself, or only its owned entities or owned collections (an owned row added, changed, or removed). The
    /// update then targets the version that was loaded, so a concurrent change that already advanced it leaves no
    /// row to update and the save fails as a concurrency conflict instead of silently overwriting it.
    /// </summary>
    internal static void AdvanceAggregateVersions(this ChangeTracker changeTracker)
    {
        if (changeTracker.AutoDetectChangesEnabled)
        {
            changeTracker.DetectChanges();
        }

        var entries = changeTracker.Entries().ToList();
        var changedAggregates = new List<EntityEntry>();
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);

        foreach (var entry in entries)
        {
            if (entry.State is EntityState.Unchanged or EntityState.Detached)
            {
                continue;
            }

            var aggregate = entry.Metadata.IsOwned() ? FindOwningRoot(entry, entries) : entry;
            if (aggregate is { Entity: AggregateRoot, State: EntityState.Unchanged or EntityState.Modified } &&
                seen.Add(aggregate.Entity))
            {
                changedAggregates.Add(aggregate);
            }
        }

        foreach (var aggregate in changedAggregates)
        {
            var version = aggregate.Property(nameof(AggregateRoot.Version));

            // Derived from the loaded value, so saving again after a failed attempt does not skip a version.
            version.CurrentValue = (long)version.OriginalValue! + 1;
        }
    }

    /// <summary>
    /// Walks an owned entry up its ownership chain to the entity that is not owned. It matches foreign key values
    /// rather than navigations, so an owned item already removed from its collection still finds its owner.
    /// </summary>
    private static EntityEntry? FindOwningRoot(EntityEntry entry, IReadOnlyList<EntityEntry> entries)
    {
        var current = entry;
        while (current.Metadata.IsOwned())
        {
            var ownership = current.Metadata.FindOwnership()!;
            var owner = FindOwner(current, ownership, entries);
            if (owner is null)
            {
                return null;
            }

            current = owner;
        }

        return current;
    }

    private static EntityEntry? FindOwner(EntityEntry owned, IForeignKey ownership, IReadOnlyList<EntityEntry> entries)
    {
        var foreignKey = ownership.Properties
            .Select(property => owned.State == EntityState.Deleted
                ? owned.Property(property).OriginalValue
                : owned.Property(property).CurrentValue)
            .ToArray();

        return entries.FirstOrDefault(candidate =>
            candidate.Metadata == ownership.PrincipalEntityType &&
            ownership.PrincipalKey.Properties
                .Select(property => candidate.Property(property).CurrentValue)
                .SequenceEqual(foreignKey));
    }
}
