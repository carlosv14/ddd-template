namespace DddTemplate.ServiceDefaults;

/// <summary>
/// Tags that place a health check on a probe endpoint: <see cref="Live"/> checks run on <c>/health/live</c>,
/// <see cref="Ready"/> checks on <c>/health/ready</c>. An untagged check runs on neither.
/// </summary>
public static class HealthCheckTags
{
    /// <summary>The process is up and able to answer; never depends on anything outside it.</summary>
    public const string Live = "live";

    /// <summary>The app can serve traffic: its dependencies (database, brokers, ...) are reachable.</summary>
    public const string Ready = "ready";
}
