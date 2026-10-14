using Microsoft.Extensions.Configuration;

namespace BusinessManagement.Platform.Documents.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _storageRoot;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configuredPath = configuration["FileStorage:LocalRootPath"];
        _storageRoot = !string.IsNullOrWhiteSpace(configuredPath)
            ? configuredPath
            : Path.Combine(AppContext.BaseDirectory, "App_Data", "FileStorage");

        if (!Directory.Exists(_storageRoot))
        {
            Directory.CreateDirectory(_storageRoot);
        }
    }

    public async Task<string> SaveFileAsync(
        Guid tenantId,
        string entityName,
        string fileName,
        Stream contentStream,
        CancellationToken ct = default)
    {
        var sanitizedEntity = string.Concat(entityName.Split(Path.GetInvalidFileNameChars()));
        var sanitizedFileName = string.Concat(fileName.Split(Path.GetInvalidFileNameChars()));

        var tenantDir = Path.Combine(_storageRoot, tenantId.ToString(), sanitizedEntity);
        if (!Directory.Exists(tenantDir))
        {
            Directory.CreateDirectory(tenantDir);
        }

        var uniquePrefix = Guid.NewGuid().ToString("N");
        var relativePath = Path.Combine(tenantId.ToString(), sanitizedEntity, $"{uniquePrefix}_{sanitizedFileName}");
        var absolutePath = Path.Combine(_storageRoot, relativePath);

        using var fileStream = new FileStream(absolutePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
        if (contentStream.CanSeek)
        {
            contentStream.Seek(0, SeekOrigin.Begin);
        }
        await contentStream.CopyToAsync(fileStream, ct);

        return relativePath.Replace('\\', '/');
    }

    public Task<Stream?> GetFileStreamAsync(
        string storagePath,
        CancellationToken ct = default)
    {
        var sanitizedRelative = storagePath.Replace('/', Path.DirectorySeparatorChar);
        var absolutePath = Path.Combine(_storageRoot, sanitizedRelative);

        if (!File.Exists(absolutePath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(absolutePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task<bool> DeleteFileAsync(
        string storagePath,
        CancellationToken ct = default)
    {
        var sanitizedRelative = storagePath.Replace('/', Path.DirectorySeparatorChar);
        var absolutePath = Path.Combine(_storageRoot, sanitizedRelative);

        if (File.Exists(absolutePath))
        {
            File.Delete(absolutePath);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }
}
