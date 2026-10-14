namespace BusinessManagement.Platform.Documents.Services;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(
        Guid tenantId,
        string entityName,
        string fileName,
        Stream contentStream,
        CancellationToken ct = default);

    Task<Stream?> GetFileStreamAsync(
        string storagePath,
        CancellationToken ct = default);

    Task<bool> DeleteFileAsync(
        string storagePath,
        CancellationToken ct = default);
}
