using DddTemplate.Domain.Primitives;

namespace DddTemplate.UnitTests.Infrastructure.Domain;

/// <summary>A test-only entity for exercising <see cref="Entity"/> identity and equality.</summary>
internal sealed class ProbeEntity : Entity
{
    internal ProbeEntity()
    {
    }

    internal ProbeEntity(Guid id)
        : base(id)
    {
    }

    internal string Name { get; set; } = string.Empty;
}
