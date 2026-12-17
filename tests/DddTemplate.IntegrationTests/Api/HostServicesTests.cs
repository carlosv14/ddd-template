using System.Net;
using DddTemplate.IntegrationTests.Infrastructure.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public sealed class HostServicesTests(HostFactory factory)
{
    [Fact]
    public void HostReadsTheSystemClock()
    {
        var timeProvider = factory.Services.GetRequiredService<TimeProvider>();

        Assert.Same(TimeProvider.System, timeProvider);
    }

    [Fact]
    public void HostTrustsForwardedHeadersOnlyFromLoopbackByDefault()
    {
        var options = factory.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, options.ForwardedHeaders);
        Assert.Equal([IPAddress.IPv6Loopback], options.KnownProxies);
        Assert.Equal([System.Net.IPNetwork.Parse("127.0.0.0/8")], options.KnownIPNetworks);
    }

    [Fact]
    public async Task HostAlsoTrustsTheConfiguredProxiesAndNetworks()
    {
        await using var host = factory.WithWebHostBuilder(builder => builder
            .UseSetting("ForwardedHeaders:KnownProxies:0", "10.0.0.5")
            .UseSetting("ForwardedHeaders:KnownProxies:1", "fd00::5")
            .UseSetting("ForwardedHeaders:KnownNetworks", "172.16.0.0/12, 192.168.0.0/16"));

        var options = host.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        Assert.Equal(
            [IPAddress.IPv6Loopback, IPAddress.Parse("10.0.0.5"), IPAddress.Parse("fd00::5")],
            options.KnownProxies);
        Assert.Equal(
            [
                System.Net.IPNetwork.Parse("127.0.0.0/8"),
                System.Net.IPNetwork.Parse("172.16.0.0/12"),
                System.Net.IPNetwork.Parse("192.168.0.0/16")
            ],
            options.KnownIPNetworks);
    }

    [Fact]
    public async Task InvalidForwardedHeadersSettingStopsTheHost()
    {
        await using var host = factory.WithWebHostBuilder(builder => builder
            .UseSetting("ForwardedHeaders:KnownNetworks", "not-a-network"));

        var exception = Assert.ThrowsAny<Exception>(() => host.Services);

        Assert.Contains("ForwardedHeaders:KnownNetworks", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ReadinessChecksTheDatabaseAndLivenessDoesNot()
    {
        var registrations = factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        var ready = Assert.Single(registrations, registration => registration.Tags.Contains("ready"));
        Assert.Equal("AppDbContext", ready.Name);
        Assert.DoesNotContain("live", ready.Tags);
    }
}
