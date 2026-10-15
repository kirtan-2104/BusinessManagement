using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class StorageEnvironmentalLog : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid StorageBinId { get; private set; }
    public string BinCode { get; private set; } = string.Empty;

    public DateTime LogTimestamp { get; private set; }
    public decimal RecordedTemperatureCelsius { get; private set; }
    public decimal RecordedHumidityPercentage { get; private set; }
    public StorageCondition ConditionStatus { get; private set; } = StorageCondition.Optimal;
    public string? Remarks { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected StorageEnvironmentalLog() : base(Guid.NewGuid()) { }

    public StorageEnvironmentalLog(
        Guid id,
        Guid tenantId,
        Guid storageBinId,
        string binCode,
        DateTime logTimestamp,
        decimal recordedTemperatureCelsius,
        decimal recordedHumidityPercentage,
        StorageCondition conditionStatus,
        string? remarks = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        StorageBinId = storageBinId;
        BinCode = binCode;
        LogTimestamp = logTimestamp;
        RecordedTemperatureCelsius = recordedTemperatureCelsius;
        RecordedHumidityPercentage = recordedHumidityPercentage;
        ConditionStatus = conditionStatus;
        Remarks = remarks;
    }
}
