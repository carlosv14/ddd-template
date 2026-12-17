namespace DddTemplate.IntegrationTests.Infrastructure.Data;

/// <summary>An owned value object of <see cref="ProbeAggregate"/>, mapped into the aggregate's own table.</summary>
internal sealed record ProbeNote(string Text);
