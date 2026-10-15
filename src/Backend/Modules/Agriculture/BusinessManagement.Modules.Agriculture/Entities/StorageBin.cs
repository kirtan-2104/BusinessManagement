using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class StorageBin : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string FacilityName { get; private set; } = string.Empty;
    public string BinCode { get; private set; } = string.Empty;
    public StorageType StorageType { get; private set; } = StorageType.DryWarehouse;

    public decimal CapacityMT { get; private set; }
    public decimal CurrentUtilizationMT { get; private set; }
    public decimal AvailableCapacityMT => Math.Max(0, CapacityMT - CurrentUtilizationMT);

    public decimal TargetTemperatureCelsius { get; private set; }
    public decimal TargetHumidityPercentage { get; private set; }
    public bool IsOperational { get; private set; } = true;
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected StorageBin() : base(Guid.NewGuid()) { }

    public StorageBin(
        Guid id,
        Guid tenantId,
        string facilityName,
        string binCode,
        StorageType storageType,
        decimal capacityMT,
        decimal targetTemperatureCelsius,
        decimal targetHumidityPercentage,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        FacilityName = facilityName;
        BinCode = binCode;
        StorageType = storageType;
        CapacityMT = capacityMT;
        CurrentUtilizationMT = 0;
        TargetTemperatureCelsius = targetTemperatureCelsius;
        TargetHumidityPercentage = targetHumidityPercentage;
        Notes = notes;
        IsOperational = true;
    }

    public void Allocate(decimal quantityMT)
    {
        if (CurrentUtilizationMT + quantityMT > CapacityMT)
        {
            throw new InvalidOperationException($"Bin {BinCode} capacity of {CapacityMT} MT exceeded. Attempted total: {CurrentUtilizationMT + quantityMT} MT.");
        }
        CurrentUtilizationMT += quantityMT;
    }

    public void Deallocate(decimal quantityMT)
    {
        CurrentUtilizationMT = Math.Max(0, CurrentUtilizationMT - quantityMT);
    }

    public void UpdateEnvironmentalTargets(decimal targetTemp, decimal targetHumidity)
    {
        TargetTemperatureCelsius = targetTemp;
        TargetHumidityPercentage = targetHumidity;
    }

    public void SetOperational(bool isOperational)
    {
        IsOperational = isOperational;
    }
}
