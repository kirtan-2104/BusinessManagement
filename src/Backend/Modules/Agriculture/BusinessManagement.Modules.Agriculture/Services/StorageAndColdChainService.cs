using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Agriculture.Services;

public class StorageAndColdChainService : IStorageAndColdChainService
{
    private readonly AgricultureDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public StorageAndColdChainService(AgricultureDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<StorageBinDto>> GetStorageBinsAsync(StorageType? type = null, bool? operationalOnly = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StorageBins.AsNoTracking();

        if (type.HasValue)
        {
            query = query.Where(b => b.StorageType == type.Value);
        }
        if (operationalOnly.HasValue)
        {
            query = query.Where(b => b.IsOperational == operationalOnly.Value);
        }

        var list = await query.OrderBy(b => b.FacilityName).ThenBy(b => b.BinCode).ToListAsync(cancellationToken);
        return list.Select(MapBin).ToList();
    }

    public async Task<StorageBinDto> GetStorageBinByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bin = await _dbContext.StorageBins.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Storage bin with ID {id} was not found.");

        return MapBin(bin);
    }

    public async Task<StorageBinDto> CreateStorageBinAsync(CreateStorageBinRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.StorageBins.AnyAsync(b => b.BinCode == request.BinCode && b.FacilityName == request.FacilityName, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException($"Storage bin '{request.BinCode}' in facility '{request.FacilityName}' already exists.");
        }

        var bin = new StorageBin(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.FacilityName,
            request.BinCode,
            request.StorageType,
            request.CapacityMT,
            request.TargetTemperatureCelsius,
            request.TargetHumidityPercentage,
            request.Notes
        );

        _dbContext.StorageBins.Add(bin);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapBin(bin);
    }

    public async Task<StorageBinDto> UpdateTargetsAsync(Guid id, UpdateStorageTargetsRequest request, CancellationToken cancellationToken = default)
    {
        var bin = await _dbContext.StorageBins.FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Storage bin with ID {id} was not found.");

        bin.UpdateEnvironmentalTargets(request.TargetTemperatureCelsius, request.TargetHumidityPercentage);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapBin(bin);
    }

    public async Task<StorageBinDto> SetOperationalAsync(Guid id, bool isOperational, CancellationToken cancellationToken = default)
    {
        var bin = await _dbContext.StorageBins.FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Storage bin with ID {id} was not found.");

        bin.SetOperational(isOperational);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapBin(bin);
    }

    public async Task<List<StorageEnvironmentalLogDto>> GetEnvironmentalLogsAsync(Guid? binId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StorageEnvironmentalLogs.AsNoTracking();

        if (binId.HasValue)
        {
            query = query.Where(l => l.StorageBinId == binId.Value);
        }

        var list = await query.OrderByDescending(l => l.LogTimestamp).ToListAsync(cancellationToken);
        return list.Select(MapLog).ToList();
    }

    public async Task<StorageEnvironmentalLogDto> LogEnvironmentAsync(LogStorageEnvironmentRequest request, CancellationToken cancellationToken = default)
    {
        var bin = await _dbContext.StorageBins.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.StorageBinId, cancellationToken)
            ?? throw new NotFoundException($"Storage bin with ID {request.StorageBinId} was not found.");

        var log = new StorageEnvironmentalLog(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            bin.Id,
            bin.BinCode,
            request.LogTimestamp,
            request.RecordedTemperatureCelsius,
            request.RecordedHumidityPercentage,
            request.ConditionStatus,
            request.Remarks
        );

        _dbContext.StorageEnvironmentalLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapLog(log);
    }

    private static StorageBinDto MapBin(StorageBin b) => new(
        b.Id,
        b.FacilityName,
        b.BinCode,
        b.StorageType,
        b.CapacityMT,
        b.CurrentUtilizationMT,
        b.AvailableCapacityMT,
        b.TargetTemperatureCelsius,
        b.TargetHumidityPercentage,
        b.IsOperational,
        b.Notes
    );

    private static StorageEnvironmentalLogDto MapLog(StorageEnvironmentalLog l) => new(
        l.Id,
        l.StorageBinId,
        l.BinCode,
        l.LogTimestamp,
        l.RecordedTemperatureCelsius,
        l.RecordedHumidityPercentage,
        l.ConditionStatus,
        l.Remarks
    );
}
