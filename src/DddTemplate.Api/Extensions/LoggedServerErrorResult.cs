using DddTemplate.Domain.Shared.Common;

namespace DddTemplate.Api.Extensions;

internal sealed class LoggedServerErrorResult(Error error) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var logger = httpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(OperationResultHttpExtensions));

        logger.LogError(
            "Unhandled operation failure ({ErrorCode}): {ErrorDescription}",
            error.Code,
            error.Description ?? "No error description provided.");

        return Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "Unexpected error",
            extensions: new Dictionary<string, object?>
            {
                ["errors"] = new[]
                {
                    new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        ["code"] = "internal_error"
                    }
                }
            }).ExecuteAsync(httpContext);
    }
}
