namespace DddTemplate.Domain.Shared.Common;

public class OperationResult<T> : OperationResult
{
    public T? Value { get; private init; }

    protected OperationResult() { }

    public static OperationResult<T> Success(T value) =>
        new()
        {
            IsSuccess = true,
            Value = value
        };

    public new static OperationResult<T> Failure(Error error)
    {
        EnsureValidError(error);
        return new()
        {
            IsSuccess = false,
            Errors = [error]
        };
    }

    public new static OperationResult<T> Failure(IEnumerable<Error> errors) =>
        new()
        {
            IsSuccess = false,
            Errors = CopyErrors(errors)
        };

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<IReadOnlyList<Error>, TResult> onFailure) =>
        IsSuccess ? onSuccess(Value!) : onFailure(Errors);

    public static implicit operator OperationResult<T>(T value) => Success(value);

    public static implicit operator OperationResult<T>(Error error) => Failure(error);

    public static implicit operator OperationResult<T>(List<Error> errors) => Failure(errors);

    public static implicit operator OperationResult<T>(Error[] errors) => Failure(errors);
}
