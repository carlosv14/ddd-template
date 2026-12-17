using DddTemplate.AspNetCore.OperationResults;
using DddTemplate.Domain.Shared.Common;
using Microsoft.Net.Http.Headers;

namespace DddTemplate.Api.Extensions;

/// <summary>
#if (IsPwa)
/// Serves the built React PWA from <c>wwwroot</c>: hashed <c>/assets/</c> are cached forever, while the
/// app shell, service worker, and manifest are revalidated on every load so a deploy reaches installed apps.
#else
/// Serves the built React app from <c>wwwroot</c>: hashed <c>/assets/</c> are cached forever, while the
/// app shell is revalidated on every load so a deploy reaches every browser on its next visit.
#endif
/// </summary>
internal static class SpaFallbackExtensions
{
    private static readonly HashSet<string> NoCachePaths = new(StringComparer.OrdinalIgnoreCase)
    {
#if (IsPwa)
        "/index.html",
        "/sw.js",
        "/registerSW.js",
        "/manifest.webmanifest"
#else
        "/index.html"
#endif
    };

    internal static WebApplication UseSpaStaticFiles(this WebApplication app)
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = static context =>
            {
                var path = context.Context.Request.Path.Value ?? string.Empty;

                if (path.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase))
                {
                    context.Context.Response.Headers[HeaderNames.CacheControl] =
                        "public, max-age=31536000, immutable";
                    return;
                }

                if (NoCachePaths.Contains(path))
                {
                    context.Context.Response.Headers[HeaderNames.CacheControl] = "no-cache";
                }
            }
        });

        return app;
    }

    /// <summary>
    /// Maps the client-side routing fallback last: unknown <c>/api</c> routes get a 404 problem response
    /// instead of the HTML shell, and any other extension-less GET serves <c>index.html</c>.
    /// </summary>
    internal static WebApplication MapSpaFallback(this WebApplication app)
    {
        app.MapFallback("/api/{**catchAll}", static () =>
            OperationResult.Failure(
                    Error.NotFound("api.not_found", description: "The requested API endpoint does not exist."))
                .ToHttpResult());

        app.MapFallback("{*path:nonfile}", static (HttpContext httpContext, IWebHostEnvironment environment) =>
        {
            if (!HttpMethods.IsGet(httpContext.Request.Method) &&
                !HttpMethods.IsHead(httpContext.Request.Method))
            {
                return Results.NotFound();
            }

            var indexFile = environment.WebRootFileProvider.GetFileInfo("index.html");
            if (!indexFile.Exists || indexFile.PhysicalPath is null)
            {
                return Results.NotFound();
            }

            httpContext.Response.Headers[HeaderNames.CacheControl] = "no-cache";
            return Results.File(indexFile.PhysicalPath, "text/html; charset=utf-8");
        });

        return app;
    }
}
