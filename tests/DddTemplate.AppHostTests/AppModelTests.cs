using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DddTemplate.AppHostTests;

/// <summary>
/// Checks the AppHost's application model - resources, references, environment, and health checks - without
/// starting it, so no container or process runs. Values are read in publish form (e.g.
/// <c>{api.bindings.http.url}</c>) because endpoints get no address until the app starts.
/// </summary>
public sealed class AppModelTests
{
#if (IsBlazorHost)
    private const string HostName = "web";
#else
    private const string HostName = "api";
#endif

    [Fact]
    public async Task HostReportsHealthyOnlyOnceItsReadinessEndpointAnswers()
    {
        await using var builder = await CreateBuilderAsync();
        var host = GetResource<IResourceWithEnvironment>(builder, HostName);

        var healthCheck = Assert.Single(host.Annotations.OfType<HealthCheckAnnotation>());
        Assert.Contains("/health/ready", healthCheck.Key, StringComparison.Ordinal);
    }

#if (IsPostgres)
    [Fact]
    public async Task HostGetsThePostgresDatabaseAsDefaultConnectionAndWaitsForIt()
    {
        await using var builder = await CreateBuilderAsync();
        var host = GetResource<IResourceWithEnvironment>(builder, HostName);
        var database = GetResource<PostgresDatabaseResource>(builder, "database");

        var environment = await GetEnvironmentAsync(host);

        Assert.Equal("{database.connectionString}", environment["ConnectionStrings__DefaultConnection"]);
        Assert.Equal("dddtemplate", database.DatabaseName);
        Assert.Contains(host.Annotations.OfType<WaitAnnotation>(), wait => wait.Resource == database);
    }

    [Fact]
    public async Task PostgresKeepsItsDataInAVolume()
    {
        await using var builder = await CreateBuilderAsync();
        var postgres = GetResource<PostgresServerResource>(builder, "postgres");

        Assert.Contains(
            postgres.Annotations.OfType<ContainerMountAnnotation>(),
            mount => mount.Type == ContainerMountType.Volume);
    }
#else
    [Fact]
    public async Task HostKeepsTheSqliteDatabaseUnderTheAppHostDirectory()
    {
        await using var builder = await CreateBuilderAsync();
        var host = GetResource<IResourceWithEnvironment>(builder, HostName);

        var environment = await GetEnvironmentAsync(host);

        var databasePath = Path.Combine(builder.AppHostDirectory, ".data", "dddtemplate.db");
        Assert.Equal($"Data Source={databasePath}", environment["ConnectionStrings__DefaultConnection"]);
    }
#endif
#if (IsBlazorHost)

    [Fact]
    public async Task WebApiClientsCallTheWebHostsOwnHttpEndpoint()
    {
        await using var builder = await CreateBuilderAsync();
        var web = GetResource<IResourceWithEnvironment>(builder, HostName);

        var environment = await GetEnvironmentAsync(web);

        Assert.Equal("{web.bindings.http.url}", environment["Api__BaseAddress"]);
    }
#endif
#if (IsReactHost)

    [Fact]
    public async Task ViteDevServerProxiesApiCallsToTheApiOnceItIsHealthy()
    {
        await using var builder = await CreateBuilderAsync();
        var api = GetResource<IResourceWithEnvironment>(builder, HostName);
        var web = GetResource<IResourceWithEnvironment>(builder, "web");

        var environment = await GetEnvironmentAsync(web);

        Assert.Equal("{api.bindings.http.url}", environment["VITE_API_PROXY_TARGET"]);
        Assert.Contains(
            web.Annotations.OfType<WaitAnnotation>(),
            wait => wait.Resource == api && wait.WaitType == WaitType.WaitUntilHealthy);
    }
#endif

    private static Task<IDistributedApplicationTestingBuilder> CreateBuilderAsync() =>
        DistributedApplicationTestingBuilder.CreateAsync<Projects.DddTemplate_AppHost>(
            TestContext.Current.CancellationToken);

    private static TResource GetResource<TResource>(IDistributedApplicationTestingBuilder builder, string name)
        where TResource : IResource =>
        Assert.IsType<TResource>(Assert.Single(builder.Resources, resource => resource.Name == name), exactMatch: false);

    private static async Task<IReadOnlyDictionary<string, string>> GetEnvironmentAsync(IResourceWithEnvironment resource)
    {
        var configuration = await ExecutionConfigurationBuilder.Create(resource)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(
                new DistributedApplicationExecutionContext(DistributedApplicationOperation.Publish),
                NullLogger.Instance,
                TestContext.Current.CancellationToken);

        return configuration.EnvironmentVariables.ToDictionary();
    }
}
