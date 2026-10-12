namespace BusinessManagement.SharedKernel.Domain;

/// <summary>
/// Discriminated union result type to represent success or failure.
/// Avoids using exceptions for expected business failure paths.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)
            throw new InvalidOperationException("A success result cannot have an error.");
        if (!isSuccess && error == Error.None)
            throw new InvalidOperationException("A failure result must have an error.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);
    public static Result<TValue> Success<TValue>(TValue value) => new(value, true, Error.None);
    public static Result<TValue> Failure<TValue>(Error error) => new(default!, false, error);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>
/// Result with a strongly-typed value for success cases.
/// </summary>
public sealed class Result<TValue> : Result
{
    private readonly TValue _value;

    internal Result(TValue value, bool isSuccess, Error error) : base(isSuccess, error)
    {
        _value = value;
    }

    public TValue Value => IsSuccess
        ? _value
        : throw new InvalidOperationException("Cannot access value of a failed result.");

    public new static Result<TValue> Failure(Error error) => new(default!, false, error);
    public static Result<TValue> Success(TValue value) => new(value, true, Error.None);

    public static implicit operator Result<TValue>(Error error) => Failure(error);
    public static implicit operator Result<TValue>(TValue value) => Success(value);
}

/// <summary>
/// Represents a domain error with a code and human-readable message.
/// Use specific error codes so the client can handle programmatically.
/// </summary>
public sealed record Error(string Code, string Message)
{
    public string Description => Message;

    public static readonly Error None = new(string.Empty, string.Empty);

    public static Error NotFound(string entityName, object id) =>
        new($"{entityName.ToUpperInvariant()}_NOT_FOUND", $"{entityName} with ID '{id}' was not found.");

    public static Error Validation(string field, string message) =>
        new($"VALIDATION_{field.ToUpperInvariant()}", message);

    public static Error BusinessRule(string code, string message) =>
        new(code, message);

    public static Error Unauthorized(string message = "You do not have permission to perform this action.") =>
        new("UNAUTHORIZED", message);

    public static Error Conflict(string code, string message) =>
        new(code, message);
}
