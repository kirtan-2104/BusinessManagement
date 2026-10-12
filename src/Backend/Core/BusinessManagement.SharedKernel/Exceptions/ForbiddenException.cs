namespace BusinessManagement.SharedKernel.Exceptions;

/// <summary>
/// Thrown when an authenticated user does not have permission for the requested action.
/// Mapped to 403 Forbidden by the global exception handler.
/// </summary>
public class ForbiddenException : Exception
{
    public string RequiredPermission { get; }

    public ForbiddenException(string requiredPermission, string message = "You do not have permission to perform this action.")
        : base(message)
    {
        RequiredPermission = requiredPermission;
    }
}
