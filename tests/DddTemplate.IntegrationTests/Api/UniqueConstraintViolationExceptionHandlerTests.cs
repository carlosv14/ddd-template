using System.Text.Json;
using DddTemplate.Domain;
#if (IsBlazorHost)
using DddTemplate.Web.Api;
#else
using DddTemplate.Api.Extensions;
#endif
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

public sealed class UniqueConstraintViolationExceptionHandlerTests
{
    private readonly UniqueConstraintViolationExceptionHandler _handler =
        new(NullLogger<UniqueConstraintViolationExceptionHandler>.Instance);

    [Fact]
    public async Task UnmappedUniqueConstraintViolationReturnsConflictProblemDetails()
    {
        var context = CreateHttpContext();
        var exception = new UniqueConstraintViolationException(new InvalidOperationException("duplicate key"));

        var handled = await _handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);
        var error = document.RootElement.GetProperty("errors")[0];
        Assert.Equal("persistence.unique_constraint_violation", error.GetProperty("code").GetString());
    }

    [Fact]
    public async Task OtherExceptionsAreLeftToTheDefaultHandler()
    {
        var context = CreateHttpContext();

        var handled = await _handler.TryHandleAsync(
            context,
            new InvalidOperationException("unrelated failure"),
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
