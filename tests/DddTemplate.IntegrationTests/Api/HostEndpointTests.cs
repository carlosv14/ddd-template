using System.Net;
using DddTemplate.IntegrationTests.Infrastructure.Api;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public sealed class HostEndpointTests(HostFactory factory)
{
    [Fact]
    public async Task HealthEndpointReturnsHealthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
    }

#if (IsBlazorHost)
    [Fact]
    public async Task HomePageReturnsSuccess()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnknownRouteReturnsNotFoundPage()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/does-not-exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
#else
    [Fact]
    public async Task OpenApiDocumentReturnsSuccessInDevelopment()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
#endif
}
