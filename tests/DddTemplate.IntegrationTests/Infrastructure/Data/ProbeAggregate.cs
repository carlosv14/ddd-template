using DddTemplate.Domain.Primitives;

namespace DddTemplate.IntegrationTests.Infrastructure.Data;

/// <summary>
/// A test-only aggregate shaped like a real one (a unique code, an owned value, and an owned collection), so the
/// conventions and save behavior of <c>DomainDbContext</c> can be driven against the real database provider before
/// the solution has aggregates of its own.
/// </summary>
internal sealed class ProbeAggregate : AggregateRoot
{
    private readonly List<ProbeLine> _lines = [];

    internal ProbeAggregate(string code)
    {
        Code = code;
        Name = code;
        Note = new ProbeNote(string.Empty);
    }

    // For EF Core materialization.
    private ProbeAggregate()
    {
        Code = null!;
        Name = null!;
        Note = null!;
    }

    internal string Code { get; private set; }

    internal string Name { get; private set; }

    internal ProbeNote Note { get; private set; }

    internal IReadOnlyList<ProbeLine> Lines => _lines;

    /// <summary>Creates an aggregate with a code no other test uses.</summary>
    internal static ProbeAggregate CreateUnique() => new($"probe-{Guid.NewGuid():N}");

    internal void Rename(string name) => Name = name;

    internal void ChangeNote(string text) => Note = new ProbeNote(text);

    internal ProbeLine AddLine(string description)
    {
        var line = new ProbeLine(description);
        _lines.Add(line);
        return line;
    }

    internal void RemoveLine(Guid lineId) => _lines.RemoveAll(line => line.Id == lineId);
}
