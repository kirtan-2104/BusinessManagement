using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;

namespace BusinessManagement.Modules.Agriculture.Services;

public interface IStorageAndColdChainService
{
    // Storage Bins
    Task<List<StorageBinDto>> GetStorageBinsAsync(StorageType? type = null, bool? operationalOnly = null, CancellationToken cancellationToken = default);
    Task<StorageBinDto> GetStorageBinByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<StorageBinDto> CreateStorageBinAsync(CreateStorageBinRequest request, CancellationToken cancellationToken = default);
    Task<StorageBinDto> UpdateTargetsAsync(Guid id, UpdateStorageTargetsRequest request, CancellationToken cancellationToken = default);
    Task<StorageBinDto> SetOperationalAsync(Guid id, bool isOperational, CancellationToken cancellationToken = default);

    // Environmental Telemetry Logs
    Task<List<StorageEnvironmentalLogDto>> GetEnvironmentalLogsAsync(Guid? binId = null, CancellationToken cancellationToken = default);
    Task<StorageEnvironmentalLogDto> LogEnvironmentAsync(LogStorageEnvironmentRequest request, CancellationToken cancellationToken = default);
}
