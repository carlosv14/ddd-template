using System.Net;
using System.Text.Json;
using DddTemplate.Domain;
using DddTemplate.IntegrationTests.Infrastructure.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
#if (IsBlazorHost)
using HostProgram = DddTemplate.Web.Program;
#else
using HostProgram = DddTemplate.Api.Program;
#endif

namespace DddTemplate.IntegrationTests.Api;

/// <summary>
/// An exception escaping an <c>/api</c> endpoint still answers with the ProblemDetails contract in every
/// environment: exception handler backstops map known exceptions, and anything else is a 500 that reveals nothing.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ApiErrorContractTests(HostFactory factory)
{
    private const string ThrowingPath = "/api/test/throws";

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task UnhandledExceptionInApiReturnsInternalErrorProblemDetails(string environment)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var host = CreateHostThrowing(environment, () => new InvalidOperationException("secret detail"));
        using var client = host.CreateClient();

        using var response = await client.GetAsync(ThrowingPath, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("secret detail", body, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(body);
        var error = Assert.Single(document.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("""{"code":"internal_error"}""", error.GetRawText());
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task UnmappedUniqueConstraintViolationInApiReturnsConflictProblemDetails(string environment)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var host = CreateHostThrowing(
            environment,
            () => new UniqueConstraintViolationException(new InvalidOperationException("duplicate key")));
        using var client = host.CreateClient();

        using var response = await client.GetAsync(ThrowingPath, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        var error = Assert.Single(document.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("persistence.unique_constraint_violation", error.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task UnhandledConcurrencyConflictInApiReturnsConflictProblemDetails(string environment)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var host = CreateHostThrowing(
            environment,
            () => new ConcurrencyConflictException(new InvalidOperationException("stale version")));
        using var client = host.CreateClient();

        using var response = await client.GetAsync(ThrowingPath, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        var error = Assert.Single(document.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("persistence.concurrency_conflict", error.GetProperty("code").GetString());
    }

    private WebApplicationFactory<HostProgram> CreateHostThrowing(
        string environment,
        Func<Exception> exceptionFactory) =>
        factory.WithWebHostBuilder(builder => builder
            .UseEnvironment(environment)
            .ConfigureServices(services => services.AddSingleton<IStartupFilter>(
                new ThrowingEndpointStartupFilter(ThrowingPath, exceptionFactory))));
}
