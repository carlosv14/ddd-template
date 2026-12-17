using DddTemplate.AspNetCore.OperationResults;
using DddTemplate.Domain;
using DddTemplate.Domain.Shared.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DddTemplate.AspNetCore.ExceptionHandling;

/// <summary>
/// Backstop for a <see cref="UniqueConstraintViolationException"/> that no application service mapped to a
/// feature-specific Conflict result: the client still gets a 409 instead of a 500, and the log says what to fix.
/// </summary>
internal sealed class UniqueConstraintViolationExceptionHandler(
    ILogger<UniqueConstraintViolationExceptionHandler> logger) : IExceptionHandler
{
    internal static readonly Error UniqueConstraintViolated = Error.Conflict(
        "persistence.unique_constraint_violation",
        description: "The change conflicts with existing data.");

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not UniqueConstraintViolationException)
        {
            return false;
        }

        logger.LogWarning(
            exception,
            "A unique constraint rejected {Method} {Path}; map UniqueConstraintViolationException to a " +
            "feature-specific Conflict result in the application service.",
            httpContext.Request.Method,
            httpContext.Request.Path);

        await OperationResult.Failure(UniqueConstraintViolated)
            .ToHttpResult()
            .ExecuteAsync(httpContext);

        return true;
    }
}
