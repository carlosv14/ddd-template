using System.Collections.ObjectModel;

namespace DddTemplate.Domain.Shared.Common;

public readonly record struct Error
{
    public string Code { get; }
    public ErrorType Type { get; }
    public string? Field { get; }
    public IReadOnlyDictionary<string, object?>? Parameters { get; }
    public string? Description { get; }

    private Error(
        string code,
        ErrorType type,
        string? field = null,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        Code = code;
        Type = type;
        Field = string.IsNullOrWhiteSpace(field) ? null : field;
        Parameters = CopyParameters(parameters);
        Description = string.IsNullOrWhiteSpace(description) ? null : description;
    }

    public static Error Validation(
        string code,
        string? field = null,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? description = null) =>
        new(code, ErrorType.Validation, field, parameters, description);

    public static Error NotFound(
        string code,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? description = null) =>
        new(code, ErrorType.NotFound, parameters: parameters, description: description);

    public static Error Conflict(
        string code,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? description = null) =>
        new(code, ErrorType.Conflict, parameters: parameters, description: description);

    public static Error Unauthorized(
        string code,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? description = null) =>
        new(code, ErrorType.Unauthorized, parameters: parameters, description: description);

    public static Error Forbidden(
        string code,
        IReadOnlyDictionary<string, object?>? parameters = null,
        string? description = null) =>
        new(code, ErrorType.Forbidden, parameters: parameters, description: description);

    public static Error Unexpected(string code, string? description = null) =>
        new(code, ErrorType.Unexpected, description: description);

    public bool Equals(Error other) =>
        StringComparer.Ordinal.Equals(Code, other.Code) &&
        Type == other.Type &&
        StringComparer.Ordinal.Equals(Field, other.Field) &&
        StringComparer.Ordinal.Equals(Description, other.Description) &&
        ParametersEqual(Parameters, other.Parameters);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Code, StringComparer.Ordinal);
        hash.Add(Type);
        hash.Add(Field, StringComparer.Ordinal);
        hash.Add(Description, StringComparer.Ordinal);

        if (Parameters is not null)
        {
            foreach (var key in Parameters.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                hash.Add(key, StringComparer.Ordinal);
                hash.Add(Parameters[key]);
            }
        }

        return hash.ToHashCode();
    }

    private static ReadOnlyDictionary<string, object?>? CopyParameters(
        IReadOnlyDictionary<string, object?>? parameters)
    {
        if (parameters is null || parameters.Count == 0)
        {
            return null;
        }

        var copy = new Dictionary<string, object?>(parameters.Count, StringComparer.Ordinal);
        foreach (var (key, value) in parameters)
        {
            copy[key] = value;
        }

        return new ReadOnlyDictionary<string, object?>(copy);
    }

    private static bool ParametersEqual(
        IReadOnlyDictionary<string, object?>? left,
        IReadOnlyDictionary<string, object?>? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null || left.Count != right.Count)
        {
            return false;
        }

        foreach (var (key, leftValue) in left)
        {
            if (!right.TryGetValue(key, out var rightValue) || !Equals(leftValue, rightValue))
            {
                return false;
            }
        }

        return true;
    }
}
