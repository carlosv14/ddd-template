using System.Diagnostics;
using DddTemplate.IntegrationTests.Infrastructure.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public sealed class TelemetryTests(HostFactory factory)
{
    [Fact]
    public void TracesNameTheServiceAfterTheHostApplication()
    {
        var tracerProvider = factory.Services.GetRequiredService<TracerProvider>();

        var serviceName = tracerProvider.GetResource().Attributes
            .Single(attribute => attribute.Key == "service.name")
            .Value;

        Assert.Equal(typeof(HostFactory).BaseType!.GetGenericArguments()[0].Assembly.GetName().Name, serviceName);
    }

    [Fact]
    public async Task RequestsAreTracedButHealthProbesAreNot()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var exported = new List<Activity>();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddInMemoryExporter(exported))));
        using var client = host.CreateClient();

        using (await client.GetAsync("/health/live", cancellationToken))
        using (await client.GetAsync("/health/ready", cancellationToken))
        using (await client.GetAsync("/api/does-not-exist", cancellationToken))
        {
        }

        // The server span ends just after the response is sent, so wait for the last request's span.
        var paths = ExportedPaths(exported);
        for (var attempt = 0; attempt < 50 && !paths.Contains("/api/does-not-exist"); attempt++)
        {
            await Task.Delay(100, cancellationToken);
            paths = ExportedPaths(exported);
        }

        Assert.True(paths.Contains("/api/does-not-exist"), $"Exported server spans: [{string.Join(", ", paths)}]");
        Assert.DoesNotContain(paths, path => path.StartsWith("/health", StringComparison.Ordinal));
    }

    private static List<string> ExportedPaths(List<Activity> exported)
    {
        lock (exported)
        {
            return exported
                .Where(activity => activity.Kind == ActivityKind.Server)
                .Select(activity => activity.GetTagItem("url.path") as string ?? string.Empty)
                .ToList();
        }
    }
}
