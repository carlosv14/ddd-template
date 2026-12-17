using Microsoft.AspNetCore.Http;

namespace DddTemplate.AspNetCore.OperationResults;

internal sealed class NoContentWithLocationResult(string location) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = StatusCodes.Status204NoContent;
        httpContext.Response.Headers.Location = location;
        return Task.CompletedTask;
    }
}
