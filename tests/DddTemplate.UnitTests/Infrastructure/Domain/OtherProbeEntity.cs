using DddTemplate.Domain.Primitives;

namespace DddTemplate.UnitTests.Infrastructure.Domain;

/// <summary>A second test-only entity type, for showing that identity is scoped to the entity type.</summary>
internal sealed class OtherProbeEntity(Guid id) : Entity(id);
