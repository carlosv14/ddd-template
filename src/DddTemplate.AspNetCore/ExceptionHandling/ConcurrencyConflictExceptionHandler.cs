using DddTemplate.AspNetCore.OperationResults;
using DddTemplate.Domain;
using DddTemplate.Domain.Shared.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DddTemplate.AspNetCore.ExceptionHandling;

/// <summary>
/// Backstop for a <see cref="ConcurrencyConflictException"/> that no application service handled by retrying or
/// mapping it to a feature-specific Conflict result: the client still gets a 409 instead of a 500, and the log says
/// what to fix.
/// </summary>
internal sealed class ConcurrencyConflictExceptionHandler(
    ILogger<ConcurrencyConflictExceptionHandler> logger) : IExceptionHandler
{
    internal static readonly Error ConcurrencyConflict = Error.Conflict(
        "persistence.concurrency_conflict",
        description: "The data was changed by another request. Reload it and try again.");

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ConcurrencyConflictException)
        {
            return false;
        }

        logger.LogWarning(
            exception,
            "A concurrent change rejected {Method} {Path}; handle ConcurrencyConflictException in the application " +
            "service (IUnitOfWork.Reset() and retry, or a feature-specific Conflict result).",
            httpContext.Request.Method,
            httpContext.Request.Path);

        await OperationResult.Failure(ConcurrencyConflict)
            .ToHttpResult()
            .ExecuteAsync(httpContext);

        return true;
    }
}
