using DddTemplate.Domain.Shared.Common;

namespace DddTemplate.Api.Extensions;

internal static class OperationResultHttpExtensions
{
    internal static IResult ToHttpResult(this OperationResult result) =>
        result.IsSuccess ? Results.NoContent() : MapFailure(result);

    internal static IResult ToHttpResult<T>(this OperationResult<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : MapFailure(result);

    internal static IResult ToCreatedHttpResult<T>(
        this OperationResult<T> result,
        Func<T, string> locationFactory) =>
        result.IsSuccess
            ? Results.Created(locationFactory(result.Value!), value: null)
            : MapFailure(result);

    internal static IResult ToUpdatedHttpResult<T>(
        this OperationResult<T> result,
        Func<T, string> locationFactory) =>
        result.IsSuccess
            ? new NoContentWithLocationResult(locationFactory(result.Value!))
            : MapFailure(result);

    private static IResult MapFailure(OperationResult result)
    {
        if (result.Errors.All(error => error.Type == ErrorType.Validation))
        {
            return Problem(
                StatusCodes.Status400BadRequest,
                "Validation failed",
                result.Errors);
        }

        var error = result.FirstError;

        return error.Type switch
        {
            ErrorType.NotFound => Problem(StatusCodes.Status404NotFound, "Not found", [error]),
            ErrorType.Conflict => Problem(StatusCodes.Status409Conflict, "Conflict", [error]),
            ErrorType.Unauthorized => Problem(StatusCodes.Status401Unauthorized, "Unauthorized", [error]),
            ErrorType.Forbidden => Problem(StatusCodes.Status403Forbidden, "Forbidden", [error]),
            _ => new LoggedServerErrorResult(error)
        };
    }

    private static IResult Problem(int statusCode, string title, IReadOnlyList<Error> errors) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            extensions: new Dictionary<string, object?>
            {
                ["errors"] = errors.Select(ToErrorEntry).ToArray()
            });

    private static Dictionary<string, object?> ToErrorEntry(Error error)
    {
        var entry = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["code"] = error.Code
        };

        if (error.Field is not null)
        {
            entry["field"] = error.Field;
        }

        if (error.Parameters is not null)
        {
            entry["parameters"] = error.Parameters;
        }

        if (error.Description is not null)
        {
            entry["description"] = error.Description;
        }

        return entry;
    }
}
