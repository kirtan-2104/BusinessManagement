using BusinessManagement.Platform.Notifications.DTOs;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Notifications.Entities;

public class InAppNotification : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationSeverity Severity { get; private set; }
    public string? LinkUrl { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    protected InAppNotification() { }

    public InAppNotification(
        Guid id,
        Guid tenantId,
        Guid? userId,
        string title,
        string message,
        NotificationSeverity severity,
        string? linkUrl = null) : base(id)
    {
        TenantId = tenantId;
        UserId = userId;
        Title = title.Trim();
        Message = message.Trim();
        Severity = severity;
        LinkUrl = linkUrl?.Trim();
        IsRead = false;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void MarkAsRead()
    {
        if (!IsRead)
        {
            IsRead = true;
            ReadAtUtc = DateTime.UtcNow;
        }
    }
}
