using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace DddTemplate.ServiceDefaults;

/// <summary>
/// Honors <c>X-Forwarded-For</c> / <c>X-Forwarded-Proto</c> only from trusted reverse proxies, so the request
/// scheme and client IP are the original ones without letting any caller spoof them. ASP.NET Core trusts loopback
/// by default; <c>ForwardedHeaders:KnownProxies</c> (IP addresses) and <c>ForwardedHeaders:KnownNetworks</c>
/// (CIDR ranges) add the proxy's address, each as an array or one comma-separated value
/// (e.g. <c>ForwardedHeaders__KnownNetworks=172.16.0.0/12</c>). An invalid entry stops startup.
/// </summary>
internal sealed class ForwardedHeadersOptionsSetup(IConfiguration configuration)
    : IConfigureOptions<ForwardedHeadersOptions>
{
    internal const string SectionName = "ForwardedHeaders";

    public void Configure(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        var section = configuration.GetSection(SectionName);

        foreach (var value in ReadList(section.GetSection("KnownProxies")))
        {
            options.KnownProxies.Add(IPAddress.TryParse(value, out var address)
                ? address
                : throw Invalid("KnownProxies", value, "an IP address such as 172.18.0.1"));
        }

        foreach (var value in ReadList(section.GetSection("KnownNetworks")))
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.TryParse(value, out var network)
                ? network
                : throw Invalid("KnownNetworks", value, "a CIDR range such as 172.16.0.0/12"));
        }
    }

    private static IEnumerable<string> ReadList(IConfigurationSection section) =>
        section.GetChildren()
            .Select(child => child.Value)
            .Prepend(section.Value)
            .SelectMany(value => (value ?? string.Empty).Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static InvalidOperationException Invalid(string key, string value, string expected) =>
        new($"'{SectionName}:{key}' contains '{value}', which is not {expected}.");
}
