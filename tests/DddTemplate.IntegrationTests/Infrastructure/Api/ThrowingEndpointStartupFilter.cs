using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace DddTemplate.IntegrationTests.Infrastructure.Api;

/// <summary>
/// Gives a test host an endpoint at <c>path</c> that throws the given exception, so tests can see how the
/// host's real pipeline answers an exception from an endpoint. It selects the endpoint ahead of the host's
/// middleware, so routing keeps it and every middleware the host registers (exception handling included) runs
/// around it exactly as it would around a feature endpoint.
/// </summary>
internal sealed class ThrowingEndpointStartupFilter(string path, Func<Exception> exceptionFactory) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            var endpoint = new Endpoint(
                _ => throw exceptionFactory(),
                EndpointMetadataCollection.Empty,
                $"Throwing test endpoint {path}");

            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Path.Equals(path, StringComparison.OrdinalIgnoreCase))
                {
                    context.SetEndpoint(endpoint);
                }

                return nextMiddleware(context);
            });

            next(app);
        };
}
