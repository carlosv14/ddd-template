using DddTemplate.Domain.Shared.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DddTemplate.AspNetCore.OperationResults;

/// <summary>
/// Answers an <see cref="ErrorType.Unexpected"/> failure with a 500 whose body hides every detail
/// (<c>errors: [{ code: "internal_error" }]</c>) and logs the real errors server-side.
/// </summary>
internal sealed class LoggedServerErrorResult(IReadOnlyList<Error> errors) : IResult
{
    internal const string Title = "Unexpected error";
    internal const string InternalErrorCode = "internal_error";

    public Task ExecuteAsync(HttpContext httpContext)
    {
        var logger = httpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(OperationResultHttpExtensions));

        foreach (var error in errors)
        {
            logger.LogError(
                "Unhandled operation failure ({ErrorCode}): {ErrorDescription}",
                error.Code,
                error.Description ?? "No error description provided.");
        }

        return Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: Title,
            extensions: new Dictionary<string, object?>
            {
                ["errors"] = InternalErrorEntries()
            }).ExecuteAsync(httpContext);
    }

    internal static Dictionary<string, object?>[] InternalErrorEntries() =>
    [
        new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["code"] = InternalErrorCode
        }
    ];
}
