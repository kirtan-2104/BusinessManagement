namespace BusinessManagement.SharedKernel.Exceptions;

/// <summary>
/// Thrown when an entity or resource is not found.
/// Mapped to 404 Not Found by the global exception handler.
/// </summary>
public class NotFoundException : Exception
{
    public string EntityName { get; }
    public object Key { get; }
    public string Code { get; }

    public NotFoundException(string entityName, object key)
        : base($"Entity '{entityName}' with identifier '{key}' was not found.")
    {
        EntityName = entityName;
        Key = key;
        Code = $"{entityName.ToUpperInvariant()}_NOT_FOUND";
    }

    public NotFoundException(string message) : base(message)
    {
        EntityName = "Resource";
        Key = string.Empty;
        Code = "RESOURCE_NOT_FOUND";
    }
}
