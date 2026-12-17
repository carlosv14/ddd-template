using DddTemplate.Domain.Primitives;

namespace DddTemplate.IntegrationTests.Infrastructure.Data;

/// <summary>An owned entity of <see cref="ProbeAggregate"/>, mapped as an owned collection in its own table.</summary>
internal sealed class ProbeLine : Entity
{
    internal ProbeLine(string description)
    {
        Description = description;
    }

    // For EF Core materialization.
    private ProbeLine()
    {
        Description = null!;
    }

    internal string Description { get; private set; }
}
