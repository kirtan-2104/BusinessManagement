using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Audit.Entities;

/// <summary>
/// Immutable audit log entry tracking business and security actions per tenant.
/// Retained for 7 years for statutory compliance.
/// </summary>
public class AuditLog : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string? UserEmail { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? OldValuesJson { get; private set; }
    public string? NewValuesJson { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime TimestampUtc { get; private set; }

    protected AuditLog() { }

    public AuditLog(
        Guid id,
        Guid tenantId,
        Guid? userId,
        string? userEmail,
        string action,
        string entityName,
        string entityId,
        string? oldValuesJson = null,
        string? newValuesJson = null,
        string? ipAddress = null) : base(id)
    {
        TenantId = tenantId;
        UserId = userId;
        UserEmail = userEmail;
        Action = action.Trim().ToUpperInvariant();
        EntityName = entityName.Trim();
        EntityId = entityId.Trim();
        OldValuesJson = oldValuesJson;
        NewValuesJson = newValuesJson;
        IpAddress = ipAddress;
        TimestampUtc = DateTime.UtcNow;
    }
}
