using DddTemplate.Domain.Shared.Common;
using Xunit;

namespace DddTemplate.UnitTests.Domain;

public sealed class OperationResultTests
{
    [Fact]
    public void SuccessResultCarriesValueAndNoErrors()
    {
        var result = OperationResult<string>.Success("ok");

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal("ok", result.Value);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void AccessingFirstErrorOnSuccessResultThrows()
    {
        var result = OperationResult.Success();

        Assert.Throws<InvalidOperationException>(() => _ = result.FirstError);
    }

    [Fact]
    public void ImplicitConversionFromValueCreatesSuccessResult()
    {
        OperationResult<string> result = "ok";

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Value);
    }

    [Fact]
    public void ImplicitConversionFromCodeOnlyErrorCreatesFailureResult()
    {
        var error = Error.NotFound("orders.not_found");
        OperationResult<string> result = error;

        Assert.True(result.IsFailure);
        Assert.Equal(error, result.FirstError);
        Assert.Equal([error], result.Errors);
        Assert.Null(result.FirstError.Description);
        Assert.Null(result.FirstError.Parameters);
    }

    [Fact]
    public void ImplicitConversionFromErrorListCarriesFieldsParametersAndOptionalDescriptions()
    {
        List<Error> errors =
        [
            Error.Validation("member.username_required", field: "Username"),
            Error.Validation(
                "member.username_too_long",
                field: "Username",
                parameters: new Dictionary<string, object?> { ["max"] = 50 },
                description: "Username cannot exceed 50 characters.")
        ];

        OperationResult result = errors;

        Assert.True(result.IsFailure);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal("member.username_required", result.Errors[0].Code);
        Assert.Equal("Username", result.Errors[0].Field);
        Assert.Equal(ErrorType.Validation, result.Errors[0].Type);
        Assert.Equal(50, result.Errors[1].Parameters!["max"]);
        Assert.Equal("Username cannot exceed 50 characters.", result.Errors[1].Description);
    }

    [Fact]
    public void ErrorsWithIdenticalParametersCompareEqualByValue()
    {
        var first = Error.Validation(
            "member.username_too_long",
            field: "Username",
            parameters: new Dictionary<string, object?> { ["max"] = 50 });

        var second = Error.Validation(
            "member.username_too_long",
            field: "Username",
            parameters: new Dictionary<string, object?> { ["max"] = 50 });

        var different = Error.Validation(
            "member.username_too_long",
            field: "Username",
            parameters: new Dictionary<string, object?> { ["max"] = 100 });

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, different);
    }

    [Fact]
    public void EmptyParametersDictionaryNormalizesToNull()
    {
        var withEmpty = Error.NotFound("orders.not_found", parameters: new Dictionary<string, object?>());
        var withNull = Error.NotFound("orders.not_found");

        Assert.Null(withEmpty.Parameters);
        Assert.Equal(withNull, withEmpty);
    }

    [Fact]
    public void MatchInvokesSuccessBranchOnSuccessAndFailureBranchOnFailure()
    {
        OperationResult<int> success = 42;
        OperationResult<int> failure = Error.Conflict("orders.locked");

        var successOutput = success.Match(value => $"value:{value}", errors => $"error:{errors[0].Code}");
        var failureOutput = failure.Match(value => $"value:{value}", errors => $"error:{errors[0].Code}");

        Assert.Equal("value:42", successOutput);
        Assert.Equal("error:orders.locked", failureOutput);
    }

    [Fact]
    public void FailureRejectsUninitializedError()
    {
        Assert.Throws<ArgumentException>(() => OperationResult.Failure(default(Error)));
    }

    [Fact]
    public void FailureRejectsEmptyErrorCollection()
    {
        Assert.Throws<ArgumentException>(() => OperationResult.Failure([]));
    }
}
