using System.Text.Json;
using DddTemplate.AspNetCore.ExceptionHandling;
using DddTemplate.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

public sealed class ConcurrencyConflictExceptionHandlerTests
{
    private readonly ConcurrencyConflictExceptionHandler _handler =
        new(NullLogger<ConcurrencyConflictExceptionHandler>.Instance);

    [Fact]
    public async Task UnhandledConcurrencyConflictReturnsConflictProblemDetails()
    {
        var context = CreateHttpContext();
        var exception = new ConcurrencyConflictException(new InvalidOperationException("stale version"));

        var handled = await _handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);
        var error = Assert.Single(document.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("persistence.concurrency_conflict", error.GetProperty("code").GetString());
    }

    [Fact]
    public async Task OtherExceptionsAreLeftToTheNextHandler()
    {
        var context = CreateHttpContext();

        var handled = await _handler.TryHandleAsync(
            context,
            new UniqueConstraintViolationException(new InvalidOperationException("duplicate key")),
            TestContext.Current.CancellationToken);

        Assert.False(handled);
        Assert.Equal(0, context.Response.Body.Length);
    }

    private static DefaultHttpContext CreateHttpContext() =>
        new()
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
            Response = { Body = new MemoryStream() }
        };
}
