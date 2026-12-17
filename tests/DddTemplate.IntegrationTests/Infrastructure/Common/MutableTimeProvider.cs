namespace DddTemplate.IntegrationTests.Infrastructure.Common;

/// <summary>
/// A settable clock for tests: register it as the <see cref="TimeProvider"/> before <c>AddApplication()</c>
/// (which only adds <see cref="TimeProvider.System"/> when no clock is registered) to pin or advance "now".
/// </summary>
internal sealed class MutableTimeProvider(DateTimeOffset initialUtc) : TimeProvider
{
    private DateTimeOffset _utcNow = initialUtc;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    internal void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
}
