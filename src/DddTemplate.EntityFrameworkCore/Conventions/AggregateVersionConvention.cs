using DddTemplate.Domain.Primitives;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace DddTemplate.EntityFrameworkCore.Conventions;

/// <summary>
/// Makes <see cref="AggregateRoot.Version"/> the optimistic concurrency token of every aggregate root. It runs as
/// the property is added (not when the model is finalized) so EF Core's own conventions, such as the one that
/// copies concurrency tokens onto owned types sharing the aggregate's table, see the token.
/// <see cref="DomainDbContext"/> advances the version on save.
/// </summary>
internal sealed class AggregateVersionConvention : IPropertyAddedConvention
{
    public void ProcessPropertyAdded(
        IConventionPropertyBuilder propertyBuilder,
        IConventionContext<IConventionPropertyBuilder> context)
    {
        var property = propertyBuilder.Metadata;
        if (property.PropertyInfo?.DeclaringType == typeof(AggregateRoot) &&
            property.Name == nameof(AggregateRoot.Version))
        {
            propertyBuilder.IsConcurrencyToken(true);
        }
    }
}
