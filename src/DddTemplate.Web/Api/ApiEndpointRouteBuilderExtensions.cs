namespace DddTemplate.Web.Api;

internal static class ApiEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps the <c>/api</c> group that every feature's endpoints attach to (e.g. <c>api.MapOrderEndpoints();</c>).
    /// Endpoints are the only Web code that calls application services, so each operation runs in its own
    /// request scope; the <c>/api</c> prefix also keeps their error responses out of the HTML not-found page.
    /// </summary>
    internal static RouteGroupBuilder MapApi(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api");

        return api;
    }
}
