using BusinessManagement.Platform.Documents.DTOs;

namespace BusinessManagement.Platform.Documents.Services;

public interface IDocumentAttachmentService
{
    Task<DocumentAttachmentDto> UploadAttachmentAsync(
        string entityName,
        string entityId,
        string fileName,
        string contentType,
        Stream stream,
        CancellationToken ct = default);

    Task<IReadOnlyList<DocumentAttachmentDto>> GetAttachmentsForEntityAsync(
        string entityName,
        string entityId,
        CancellationToken ct = default);

    Task<(Stream Stream, string FileName, string ContentType)?> GetAttachmentFileAsync(
        Guid id,
        CancellationToken ct = default);

    Task<bool> DeleteAttachmentAsync(
        Guid id,
        CancellationToken ct = default);
}
