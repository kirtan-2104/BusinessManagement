using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Documents.Entities;

public class DocumentAttachment : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public string StoragePath { get; private set; } = string.Empty;
    public Guid? UploadedBy { get; private set; }
    public DateTime UploadedAtUtc { get; private set; }

    protected DocumentAttachment() { }

    public DocumentAttachment(
        Guid id,
        Guid tenantId,
        string entityName,
        string entityId,
        string fileName,
        string contentType,
        long fileSizeBytes,
        string storagePath,
        Guid? uploadedBy) : base(id)
    {
        TenantId = tenantId;
        EntityName = entityName.Trim();
        EntityId = entityId.Trim();
        FileName = fileName.Trim();
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();
        FileSizeBytes = fileSizeBytes;
        StoragePath = storagePath.Trim();
        UploadedBy = uploadedBy;
        UploadedAtUtc = DateTime.UtcNow;
    }
}
