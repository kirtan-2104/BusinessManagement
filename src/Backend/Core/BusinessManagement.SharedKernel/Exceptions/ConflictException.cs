namespace BusinessManagement.SharedKernel.Exceptions;

/// <summary>
/// Thrown when an operation conflicts with the current state of a resource (e.g. duplicate key, concurrency conflict).
/// Mapped to 409 Conflict by the global exception handler.
/// </summary>
public class ConflictException : Exception
{
    public string Code { get; }

    public ConflictException(string message, string code = "RESOURCE_CONFLICT")
        : base(message)
    {
        Code = code;
    }
}
