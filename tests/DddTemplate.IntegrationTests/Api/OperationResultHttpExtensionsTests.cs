using System.Text.Json;
using DddTemplate.Domain.Shared.Common;
#if (IsBlazorHost)
using DddTemplate.Web.Api;
#else
using DddTemplate.Api.Extensions;
#endif
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DddTemplate.IntegrationTests.Api;

public sealed class OperationResultHttpExtensionsTests
{
    [Fact]
    public async Task ToCreatedHttpResultReturnsCreatedWithLocationAndEmptyBody()
    {
        var result = OperationResult<int>.Success(42);
        var context = CreateHttpContext();

        await result.ToCreatedHttpResult(id => $"/api/items/{id}").ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status201Created, context.Response.StatusCode);
        Assert.Equal("/api/items/42", context.Response.Headers.Location.ToString());
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task ToUpdatedHttpResultReturnsNoContentWithLocationAndEmptyBody()
    {
        var result = OperationResult<int>.Success(42);
        var context = CreateHttpContext();

        await result.ToUpdatedHttpResult(id => $"/api/items/{id}").ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
        Assert.Equal("/api/items/42", context.Response.Headers.Location.ToString());
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task ToCreatedAndUpdatedHttpResultsMapFailuresToProblemDetailsWithoutLocation()
    {
        var validationError = Error.Validation("items.name_required", field: "Name");
        var createdContext = CreateHttpContext();
        await OperationResult<int>.Failure(validationError)
            .ToCreatedHttpResult(id => $"/api/items/{id}")
            .ExecuteAsync(createdContext);

        Assert.Equal(StatusCodes.Status400BadRequest, createdContext.Response.StatusCode);
        Assert.True(string.IsNullOrEmpty(createdContext.Response.Headers.Location));
        var createdError = await ReadFirstErrorAsync(createdContext);
        Assert.Equal("items.name_required", createdError.GetProperty("code").GetString());
        Assert.Equal("Name", createdError.GetProperty("field").GetString());

        var notFoundError = Error.NotFound("items.not_found");
        var updatedContext = CreateHttpContext();
        await OperationResult<int>.Failure(notFoundError)
            .ToUpdatedHttpResult(id => $"/api/items/{id}")
            .ExecuteAsync(updatedContext);

        Assert.Equal(StatusCodes.Status404NotFound, updatedContext.Response.StatusCode);
        Assert.True(string.IsNullOrEmpty(updatedContext.Response.Headers.Location));
        var updatedError = await ReadFirstErrorAsync(updatedContext);
        Assert.Equal("items.not_found", updatedError.GetProperty("code").GetString());
    }

    private static DefaultHttpContext CreateHttpContext() =>
        new()
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
            Response = { Body = new MemoryStream() }
        };

    private static async Task<JsonElement> ReadFirstErrorAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);

        return document.RootElement.GetProperty("errors")[0].Clone();
    }
}
