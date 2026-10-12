namespace BusinessManagement.SharedKernel.Exceptions;

/// <summary>
/// Base exception for business logic and domain rule violations.
/// Mapped to 400 Bad Request or 422 Unprocessable Entity by the global exception handler.
/// </summary>
public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string message, string code = "DOMAIN_RULE_VIOLATION")
        : base(message)
    {
        Code = code;
    }
}
