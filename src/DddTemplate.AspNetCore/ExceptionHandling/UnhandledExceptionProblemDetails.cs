using DddTemplate.AspNetCore.OperationResults;
using Microsoft.AspNetCore.Http;

namespace DddTemplate.AspNetCore.ExceptionHandling;

/// <summary>
/// Gives the 500 that <c>UseExceptionHandler()</c> writes for an exception no <c>IExceptionHandler</c> handled
/// the same body as an <c>Unexpected</c> operation failure: <c>errors: [{ code: "internal_error" }]</c> and
/// nothing about the exception. The framework still logs the exception and records it in metrics and traces.
/// </summary>
internal static class UnhandledExceptionProblemDetails
{
    internal static void Apply(ProblemDetailsContext context)
    {
        if (context.Exception is null ||
            context.ProblemDetails.Status != StatusCodes.Status500InternalServerError)
        {
            return;
        }

        context.ProblemDetails.Title = LoggedServerErrorResult.Title;
        context.ProblemDetails.Detail = null;
        context.ProblemDetails.Extensions["errors"] = LoggedServerErrorResult.InternalErrorEntries();
    }
}
