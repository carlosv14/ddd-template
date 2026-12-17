using System.Net;
using System.Text.Json;
using DddTemplate.Domain.Shared.Common;
using Microsoft.AspNetCore.Mvc;

namespace DddTemplate.Web.ApiClients;

/// <summary>
/// Sends requests to this host's <c>/api</c> endpoints and turns every response back into an
/// <see cref="OperationResult"/>, mirroring <c>ToHttpResult()</c>: error codes, fields, parameters,
/// and optional fallback descriptions survive the round trip, while server errors and transport failures
/// are logged and surfaced as a generic <see cref="ErrorType.Unexpected"/> error. Feature API clients build
/// the request and delegate here, so components only ever see <see cref="OperationResult"/>.
/// </summary>
internal sealed class ApiTransport(HttpClient httpClient, ILogger<ApiTransport> logger)
{
    private static readonly Error UnexpectedError = Error.Unexpected("internal_error");

    internal async Task<OperationResult> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return OperationResult.Success();
            }

            var errors = await ReadFailureAsync(request, response, cancellationToken);
            return OperationResult.Failure(errors);
        }
        catch (Exception exception) when (IsTransportFailure(exception, cancellationToken))
        {
            LogTransportFailure(request, exception);
            return UnexpectedError;
        }
    }

    internal async Task<OperationResult<T>> SendAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent)
                {
                    logger.LogError(
                        "API {Method} {Uri} returned 204 No Content where a {ResultType} body was expected.",
                        request.Method,
                        request.RequestUri,
                        typeof(T).Name);
                    return UnexpectedError;
                }

                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return OperationResult<T>.Success(value!);
            }

            var errors = await ReadFailureAsync(request, response, cancellationToken);
            return OperationResult<T>.Failure(errors);
        }
        catch (Exception exception) when (IsTransportFailure(exception, cancellationToken))
        {
            LogTransportFailure(request, exception);
            return UnexpectedError;
        }
    }

    internal async Task<OperationResult<Uri>> SendForLocationAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var location = response.Headers.Location;
                if (location is null)
                {
                    logger.LogError(
                        "API {Method} {Uri} succeeded with {StatusCode} without a Location header.",
                        request.Method,
                        request.RequestUri,
                        (int)response.StatusCode);
                    return UnexpectedError;
                }

                return OperationResult<Uri>.Success(location);
            }

            var errors = await ReadFailureAsync(request, response, cancellationToken);
            return OperationResult<Uri>.Failure(errors);
        }
        catch (Exception exception) when (IsTransportFailure(exception, cancellationToken))
        {
            LogTransportFailure(request, exception);
            return UnexpectedError;
        }
    }

    private async Task<IReadOnlyList<Error>> ReadFailureAsync(
        HttpRequestMessage request,
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var problem = await ReadProblemAsync(response, cancellationToken);

        var mapped = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => (ErrorType.Validation, "validation.failed"),
            HttpStatusCode.NotFound => (ErrorType.NotFound, "api.not_found"),
            HttpStatusCode.Conflict => (ErrorType.Conflict, "api.conflict"),
            HttpStatusCode.Unauthorized => (ErrorType.Unauthorized, "api.unauthorized"),
            HttpStatusCode.Forbidden => (ErrorType.Forbidden, "api.forbidden"),
            _ => ((ErrorType, string)?)null
        };

        if (mapped is null)
        {
            logger.LogError(
                "API {Method} {Uri} failed with {StatusCode}: {Detail}",
                request.Method,
                request.RequestUri,
                (int)response.StatusCode,
                problem?.Detail ?? problem?.Title ?? "No problem details returned.");
            return [UnexpectedError];
        }

        var (errorType, fallbackCode) = mapped.Value;
        var parsed = ReadErrors(problem, errorType);

        return parsed.Count > 0
            ? parsed
            : [CreateError(errorType, fallbackCode, field: null, parameters: null, description: problem?.Detail)];
    }

    private static List<Error> ReadErrors(ProblemDetails? problem, ErrorType errorType)
    {
        var errors = new List<Error>();

        if (problem?.Extensions.TryGetValue("errors", out var raw) != true ||
            raw is not JsonElement { ValueKind: JsonValueKind.Array } array)
        {
            return errors;
        }

        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var code = ReadString(item, "code");
            if (string.IsNullOrWhiteSpace(code))
            {
                continue;
            }

            var field = ReadString(item, "field");
            var description = ReadString(item, "description");
            var parameters = ReadParameters(item);

            errors.Add(CreateError(errorType, code, field, parameters, description));
        }

        return errors;
    }

    private static Error CreateError(
        ErrorType type,
        string code,
        string? field,
        IReadOnlyDictionary<string, object?>? parameters,
        string? description) =>
        type switch
        {
            ErrorType.Validation => Error.Validation(code, field, parameters, description),
            ErrorType.NotFound => Error.NotFound(code, parameters, description),
            ErrorType.Conflict => Error.Conflict(code, parameters, description),
            ErrorType.Unauthorized => Error.Unauthorized(code, parameters, description),
            ErrorType.Forbidden => Error.Forbidden(code, parameters, description),
            _ => Error.Unexpected(code, description)
        };

    private static string? ReadString(JsonElement obj, string propertyName) =>
        obj.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;

    private static Dictionary<string, object?>? ReadParameters(JsonElement obj)
    {
        if (!obj.TryGetProperty("parameters", out var prop) || prop.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var entry in prop.EnumerateObject())
        {
            parameters[entry.Name] = UnwrapJsonValue(entry.Value);
        }

        return parameters.Count > 0 ? parameters : null;
    }

    private static object? UnwrapJsonValue(JsonElement value) =>
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number when value.TryGetInt64(out var integer) => integer,
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => value.Clone()
        };

    private static async Task<ProblemDetails?> ReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (mediaType is not ("application/problem+json" or "application/json"))
        {
            return null;
        }

        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsTransportFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException ||
        (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);

    private void LogTransportFailure(HttpRequestMessage request, Exception exception) =>
        logger.LogError(exception, "API {Method} {Uri} could not be completed.", request.Method, request.RequestUri);
}
