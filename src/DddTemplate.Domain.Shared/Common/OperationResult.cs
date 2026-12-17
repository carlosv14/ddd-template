namespace DddTemplate.Domain.Shared.Common;

public class OperationResult
{
    private static readonly IReadOnlyList<Error> NoErrors = [];

    public bool IsSuccess { get; protected init; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; protected init; } = NoErrors;

    public Error FirstError =>
        Errors.Count > 0
            ? Errors[0]
            : throw new InvalidOperationException("Cannot access FirstError on a successful OperationResult.");

    protected OperationResult() { }

    public static OperationResult Success() => new() { IsSuccess = true };

    public static OperationResult Failure(Error error)
    {
        EnsureValidError(error);
        return new()
        {
            IsSuccess = false,
            Errors = [error]
        };
    }

    public static OperationResult Failure(IEnumerable<Error> errors) =>
        new()
        {
            IsSuccess = false,
            Errors = CopyErrors(errors)
        };

    public TResult Match<TResult>(Func<TResult> onSuccess, Func<IReadOnlyList<Error>, TResult> onFailure) =>
        IsSuccess ? onSuccess() : onFailure(Errors);

    public static implicit operator OperationResult(Error error) => Failure(error);

    public static implicit operator OperationResult(List<Error> errors) => Failure(errors);

    public static implicit operator OperationResult(Error[] errors) => Failure(errors);

    protected static void EnsureValidError(Error error)
    {
        if (string.IsNullOrWhiteSpace(error.Code))
        {
            throw new ArgumentException("An error must be created via an Error factory method.", nameof(error));
        }
    }

    protected static IReadOnlyList<Error> CopyErrors(IEnumerable<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var list = errors.ToArray();
        if (list.Length == 0)
        {
            throw new ArgumentException("A failure result must contain at least one error.", nameof(errors));
        }

        foreach (var error in list)
        {
            EnsureValidError(error);
        }

        return Array.AsReadOnly(list);
    }
}
