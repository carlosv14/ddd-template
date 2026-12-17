using DddTemplate.Domain.Shared.Common;
using Microsoft.AspNetCore.Http;

namespace DddTemplate.AspNetCore.OperationResults;

/// <summary>
/// Maps <see cref="OperationResult"/> onto HTTP: success becomes 200/201/204, and failure becomes a uniform
/// <c>ProblemDetails</c> with an <c>errors</c> array of <c>{ code, field?, parameters?, description? }</c>.
/// </summary>
public static class OperationResultHttpExtensions
{
    /// <summary>
    /// When a result mixes error types, the response reports the most fundamental one: a caller who may not
    /// make the request learns nothing about the resource, a missing resource cannot conflict, and a
    /// conflict outranks input that would otherwise be fixable. Clients map the status back to one
    /// <see cref="ErrorType"/>, so the body carries only the errors of the winning type.
    /// </summary>
    private static readonly (ErrorType Type, int StatusCode, string Title)[] FailurePrecedence =
    [
        (ErrorType.Unauthorized, StatusCodes.Status401Unauthorized, "Unauthorized"),
        (ErrorType.Forbidden, StatusCodes.Status403Forbidden, "Forbidden"),
        (ErrorType.NotFound, StatusCodes.Status404NotFound, "Not found"),
        (ErrorType.Conflict, StatusCodes.Status409Conflict, "Conflict"),
        (ErrorType.Validation, StatusCodes.Status400BadRequest, "Validation failed")
    ];

    public static IResult ToHttpResult(this OperationResult result) =>
        result.IsSuccess ? Results.NoContent() : MapFailure(result.Errors);

    public static IResult ToHttpResult<T>(this OperationResult<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : MapFailure(result.Errors);

    public static IResult ToCreatedHttpResult<T>(
        this OperationResult<T> result,
        Func<T, string> locationFactory) =>
        result.IsSuccess
            ? Results.Created(locationFactory(result.Value!), value: null)
            : MapFailure(result.Errors);

    public static IResult ToUpdatedHttpResult<T>(
        this OperationResult<T> result,
        Func<T, string> locationFactory) =>
        result.IsSuccess
            ? new NoContentWithLocationResult(locationFactory(result.Value!))
            : MapFailure(result.Errors);

    private static IResult MapFailure(IReadOnlyList<Error> errors)
    {
        var unexpected = errors.Where(error => error.Type == ErrorType.Unexpected).ToArray();
        if (unexpected.Length > 0)
        {
            return new LoggedServerErrorResult(unexpected);
        }

        foreach (var (type, statusCode, title) in FailurePrecedence)
        {
            var matching = errors.Where(error => error.Type == type).ToArray();
            if (matching.Length > 0)
            {
                return Problem(statusCode, title, matching);
            }
        }

        // Unreachable while FailurePrecedence lists every ErrorType but Unexpected; a new ErrorType must be
        // added there, and until it is, it surfaces as a logged 500 rather than a silent misclassification.
        return new LoggedServerErrorResult(errors);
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
