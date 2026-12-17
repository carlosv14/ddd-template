using System.Text.Json;
using DddTemplate.AspNetCore.OperationResults;
using DddTemplate.Domain.Shared.Common;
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

    [Fact]
    public async Task SeveralValidationErrorsAllReachTheBody()
    {
        var context = CreateHttpContext();

        await OperationResult.Failure(
            [
                Error.Validation("items.name_required", field: "Name"),
                Error.Validation("items.price_negative", field: "Price")
            ])
            .ToHttpResult()
            .ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(["items.name_required", "items.price_negative"], await ReadErrorCodesAsync(context));
    }

    [Fact]
    public async Task SeveralErrorsOfOneNonValidationTypeAllReachTheBody()
    {
        var context = CreateHttpContext();

        await OperationResult.Failure([Error.Conflict("items.name_taken"), Error.Conflict("items.sku_taken")])
            .ToHttpResult()
            .ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        Assert.Equal(["items.name_taken", "items.sku_taken"], await ReadErrorCodesAsync(context));
    }

    public static TheoryData<Error[], int, string[]> MixedErrorSets => new()
    {
        {
            [Error.Validation("items.name_required", field: "Name"), Error.Conflict("items.name_taken")],
            StatusCodes.Status409Conflict,
            ["items.name_taken"]
        },
        {
            [Error.Conflict("items.name_taken"), Error.NotFound("items.not_found"), Error.Conflict("items.sku_taken")],
            StatusCodes.Status404NotFound,
            ["items.not_found"]
        },
        {
            [Error.NotFound("items.not_found"), Error.Forbidden("items.forbidden")],
            StatusCodes.Status403Forbidden,
            ["items.forbidden"]
        },
        {
            [Error.Forbidden("items.forbidden"), Error.Unauthorized("auth.required"), Error.Validation("items.name_required")],
            StatusCodes.Status401Unauthorized,
            ["auth.required"]
        }
    };

    [Theory]
    [MemberData(nameof(MixedErrorSets))]
    public async Task MixedErrorTypesReturnTheHighestPrecedenceStatusWithOnlyItsErrors(
        Error[] errors,
        int expectedStatusCode,
        string[] expectedCodes)
    {
        var context = CreateHttpContext();

        await OperationResult.Failure(errors).ToHttpResult().ExecuteAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        Assert.Equal(expectedCodes, await ReadErrorCodesAsync(context));
    }

    [Fact]
    public async Task AnyUnexpectedErrorReturnsInternalErrorWithoutDetails()
    {
        var context = CreateHttpContext();

        await OperationResult<int>.Failure(
            [
                Error.Validation("items.name_required", field: "Name"),
                Error.Unexpected("items.storage_failed", "disk full")
            ])
            .ToHttpResult()
            .ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal(["internal_error"], await ReadErrorCodesAsync(context));
        var error = await ReadFirstErrorAsync(context);
        Assert.Equal("""{"code":"internal_error"}""", error.GetRawText());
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

    private static async Task<string[]> ReadErrorCodesAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);

        return document.RootElement.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("code").GetString()!)
            .ToArray();
    }
}
