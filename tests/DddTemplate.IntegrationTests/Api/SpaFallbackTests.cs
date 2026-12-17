#if (IsReactHost)
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DddTemplate.IntegrationTests.Infrastructure.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public sealed class SpaFallbackTests : IAsyncDisposable
{
    private const string IndexHtml = "<!doctype html><html><body><div id=\"root\"></div></body></html>";
    private const string ManifestJson = """{"name":"DddTemplate"}""";
    private const string HashedAssetJs = "console.log('app');";

    private readonly string _webRootPath;
    private readonly WebApplicationFactory<DddTemplate.Api.Program> _factory;

    public SpaFallbackTests(HostFactory baseFactory)
    {
        _webRootPath = Path.Combine(
            Path.GetTempPath(),
            $"dddtemplate-wwwroot-{Guid.NewGuid():N}");

        Directory.CreateDirectory(Path.Combine(_webRootPath, "assets"));
        File.WriteAllText(Path.Combine(_webRootPath, "index.html"), IndexHtml);
        File.WriteAllText(Path.Combine(_webRootPath, "manifest.webmanifest"), ManifestJson);
        File.WriteAllText(Path.Combine(_webRootPath, "assets", "app-abc123.js"), HashedAssetJs);

        _factory = baseFactory.WithWebHostBuilder(builder => builder.UseWebRoot(_webRootPath));
    }

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        if (Directory.Exists(_webRootPath))
        {
            Directory.Delete(_webRootPath, recursive: true);
        }
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/some/client/route")]
    public async Task ClientRoutesServeIndexHtmlWithNoCacheHeader(string path)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(IndexHtml, body);
        Assert.True(response.Headers.CacheControl?.NoCache);
    }

#if (IsPwa)
    [Fact]
    public async Task PwaManifestIsServedWithNoCacheHeader()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/manifest.webmanifest", cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ManifestJson, body);
        Assert.True(response.Headers.CacheControl?.NoCache);
    }
#endif

    [Fact]
    public async Task HashedAssetIsServedWithImmutableCacheHeader()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/assets/app-abc123.js", cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HashedAssetJs, body);
        Assert.True(response.Headers.CacheControl?.Public);
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl?.MaxAge);
        Assert.Contains("immutable", response.Headers.CacheControl?.Extensions.Select(e => e.Name) ?? []);
    }

    [Fact]
    public async Task MissingStaticFileReturnsNotFoundInsteadOfSpaIndex()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/assets/missing.js", cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/api")]
    [InlineData("/api/nonexistent")]
    [InlineData("/api/feature/nonexistent")]
    public async Task UnknownApiRoutesReturnNotFoundProblemDetailsInsteadOfSpaIndex(string path)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path, cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var problem = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);
        Assert.NotNull(problem);
        var errors = problem.RootElement.GetProperty("errors");
        Assert.Equal("api.not_found", errors[0].GetProperty("code").GetString());
    }
}
#endif
