#if (IsBlazorHost)
using System.Net;
using System.Text;
using DddTemplate.Domain.Shared.Common;
using DddTemplate.IntegrationTests.Infrastructure.Api;
using DddTemplate.Web.ApiClients;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

public sealed class ApiTransportTests
{
    [Fact]
    public async Task SendForLocationAsyncReturnsLocationOnCreatedResponse()
    {
        using var handler = new StubHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Created);
            response.Headers.Location = new Uri("/api/items/42", UriKind.Relative);
            return response;
        });

        var transport = CreateTransport(handler);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/items");

        var result = await transport.SendForLocationAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("/api/items/42", result.Value?.ToString());
    }

    [Fact]
    public async Task SendForLocationAsyncReturnsLocationOnNoContentResponse()
    {
        using var handler = new StubHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.NoContent);
            response.Headers.Location = new Uri("/api/items/42", UriKind.Relative);
            return response;
        });

        var transport = CreateTransport(handler);
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/items/42");

        var result = await transport.SendForLocationAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("/api/items/42", result.Value?.ToString());
    }

    [Fact]
    public async Task SendForLocationAsyncReturnsUnexpectedErrorWhenLocationIsMissing()
    {
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.Created));

        var transport = CreateTransport(handler);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/items");

        var result = await transport.SendForLocationAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unexpected, result.FirstError.Type);
        Assert.Equal("internal_error", result.FirstError.Code);
    }

    [Fact]
    public async Task SendForLocationAsyncMapsProblemDetailsErrorsOnFailure()
    {
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
                """{"title":"Not found","status":404,"errors":[{"code":"items.not_found"}]}""",
                Encoding.UTF8,
                "application/problem+json")
        });

        var transport = CreateTransport(handler);
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/items/42");

        var result = await transport.SendForLocationAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.FirstError.Type);
        Assert.Equal("items.not_found", result.FirstError.Code);
    }

    private static ApiTransport CreateTransport(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost")
        };

        return new ApiTransport(httpClient, NullLogger<ApiTransport>.Instance);
    }
}
#endif
