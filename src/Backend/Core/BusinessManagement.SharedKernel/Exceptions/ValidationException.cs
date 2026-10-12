namespace BusinessManagement.SharedKernel.Exceptions;

/// <summary>
/// Thrown when request payload fails validation rules.
/// Mapped to 422 Unprocessable Entity by the global exception handler.
/// </summary>
public class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation failures have occurred.")
    {
        Errors = errors;
    }

    public ValidationException(string field, string message)
        : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]>
        {
            [field] = new[] { message }
        };
    }
}
