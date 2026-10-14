using BusinessManagement.Platform.Documents.DTOs;
using BusinessManagement.Platform.Documents.Entities;
using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Documents.Services;

public class DocumentAttachmentService : IDocumentAttachmentService
{
    private readonly DocumentsDbContext _dbContext;
    private readonly IFileStorageService _fileStorageService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public DocumentAttachmentService(
        DocumentsDbContext dbContext,
        IFileStorageService fileStorageService,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<DocumentAttachmentDto> UploadAttachmentAsync(
        string entityName,
        string entityId,
        string fileName,
        string contentType,
        Stream stream,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityName);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var tenantId = _tenantContext.TenantId;
        var fileSize = stream.CanSeek ? stream.Length : 0;

        var storagePath = await _fileStorageService.SaveFileAsync(
            tenantId,
            entityName,
            fileName,
            stream,
            ct);

        var attachment = new DocumentAttachment(
            Guid.NewGuid(),
            tenantId,
            entityName,
            entityId,
            fileName,
            contentType,
            fileSize,
            storagePath,
            _currentUserContext.UserId);

        _dbContext.DocumentAttachments.Add(attachment);
        await _dbContext.SaveChangesAsync(ct);

        return MapToDto(attachment);
    }

    public async Task<IReadOnlyList<DocumentAttachmentDto>> GetAttachmentsForEntityAsync(
        string entityName,
        string entityId,
        CancellationToken ct = default)
    {
        var attachments = await _dbContext.DocumentAttachments
            .AsNoTracking()
            .Where(d => d.EntityName == entityName && d.EntityId == entityId)
            .OrderByDescending(d => d.UploadedAtUtc)
            .ToListAsync(ct);

        return attachments.Select(MapToDto).ToList();
    }

    public async Task<(Stream Stream, string FileName, string ContentType)?> GetAttachmentFileAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var attachment = await _dbContext.DocumentAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, ct);

        if (attachment == null)
        {
            return null;
        }

        var stream = await _fileStorageService.GetFileStreamAsync(attachment.StoragePath, ct);
        if (stream == null)
        {
            return null;
        }

        return (stream, attachment.FileName, attachment.ContentType);
    }

    public async Task<bool> DeleteAttachmentAsync(Guid id, CancellationToken ct = default)
    {
        var attachment = await _dbContext.DocumentAttachments
            .FirstOrDefaultAsync(d => d.Id == id, ct);

        if (attachment == null)
        {
            return false;
        }

        await _fileStorageService.DeleteFileAsync(attachment.StoragePath, ct);

        _dbContext.DocumentAttachments.Remove(attachment);
        await _dbContext.SaveChangesAsync(ct);

        return true;
    }

    private static DocumentAttachmentDto MapToDto(DocumentAttachment a) => new()
    {
        Id = a.Id,
        EntityName = a.EntityName,
        EntityId = a.EntityId,
        FileName = a.FileName,
        ContentType = a.ContentType,
        FileSizeBytes = a.FileSizeBytes,
        UploadedAtUtc = a.UploadedAtUtc
    };
}
