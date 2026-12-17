using DddTemplate.Domain.Primitives;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace DddTemplate.EntityFrameworkCore.Conventions;

/// <summary>
/// Marks <see cref="Entity.Id"/> as never generated on every entity type, owned ones included: the domain assigns a
/// version 7 GUID at construction, so neither EF Core nor the database may replace it. Runs while the model is
/// finalized, after the key conventions that would otherwise mark a GUID key as generated on add.
/// </summary>
internal sealed class DomainAssignedKeyConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(
        IConventionModelBuilder modelBuilder,
        IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (!typeof(Entity).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            entityType.FindProperty(nameof(Entity.Id))?.Builder.ValueGenerated(ValueGenerated.Never);
        }
    }
}
