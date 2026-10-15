using BusinessManagement.Modules.Agriculture.Entities;

namespace BusinessManagement.Modules.Agriculture.DTOs;

// --- Crop Season DTOs ---
public record CreateCropSeasonRequest(
    string SeasonName,
    SeasonType SeasonType,
    int Year,
    DateTime StartDate,
    DateTime EndDate,
    string? Description = null
);

public record UpdateCropSeasonRequest(
    string SeasonName,
    SeasonType SeasonType,
    int Year,
    DateTime StartDate,
    DateTime EndDate,
    string? Description = null
);

public record CropSeasonDto(
    Guid Id,
    string SeasonName,
    SeasonType SeasonType,
    int Year,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive,
    string? Description
);

// --- Commodity DTOs ---
public record CreateCommodityRequest(
    string CommodityCode,
    string Name,
    CommodityCategory Category,
    string StandardUnit,
    decimal MoistureTolerancePercentage,
    decimal ForeignMatterTolerancePercentage,
    bool IsPerishable,
    string? Description = null
);

public record UpdateCommodityRequest(
    string Name,
    CommodityCategory Category,
    string StandardUnit,
    decimal MoistureTolerancePercentage,
    decimal ForeignMatterTolerancePercentage,
    bool IsPerishable,
    string? Description = null
);

public record CommodityDto(
    Guid Id,
    string CommodityCode,
    string Name,
    CommodityCategory Category,
    string StandardUnit,
    decimal MoistureTolerancePercentage,
    decimal ForeignMatterTolerancePercentage,
    bool IsPerishable,
    string? Description
);

// --- Mandi Market Pricing DTOs ---
public record RecordMandiPriceRequest(
    string MandiMarketName,
    string State,
    Guid CommodityId,
    QualityGrade QualityGrade,
    DateTime PriceDate,
    decimal MinPricePerQuintal,
    decimal MaxPricePerQuintal,
    decimal ModalPricePerQuintal,
    decimal ArrivalsQuantityMT
);

public record MandiMarketPriceDto(
    Guid Id,
    string MandiMarketName,
    string State,
    Guid CommodityId,
    string CommodityName,
    QualityGrade QualityGrade,
    DateTime PriceDate,
    decimal MinPricePerQuintal,
    decimal MaxPricePerQuintal,
    decimal ModalPricePerQuintal,
    decimal ArrivalsQuantityMT
);

// --- Weighbridge Ticket DTOs ---
public record CreateWeighbridgeTicketRequest(
    string VehicleNumber,
    string DriverName,
    decimal GrossWeightKg,
    decimal TareWeightKg,
    string WeighmasterName,
    DateTime TicketTime,
    string? Remarks = null
);

public record UpdateTareWeightRequest(
    decimal TareWeightKg
);

public record WeighbridgeTicketDto(
    Guid Id,
    string TicketNumber,
    string VehicleNumber,
    string DriverName,
    decimal GrossWeightKg,
    decimal TareWeightKg,
    decimal NetWeightKg,
    string WeighmasterName,
    DateTime TicketTime,
    string? Remarks
);

// --- Harvest Lot DTOs ---
public record CreateHarvestLotRequest(
    Guid CropSeasonId,
    Guid CommodityId,
    Guid FarmerPartyId,
    string FarmerName,
    DateTime HarvestDate,
    decimal NetWeightKg,
    decimal AgreedPricePerKg,
    decimal MoisturePercentage = 0,
    QualityGrade QualityGrade = QualityGrade.FAQ,
    Guid? WeighbridgeTicketId = null,
    string? Notes = null
);

public record InspectHarvestLotRequest(
    decimal MoisturePercentage,
    QualityGrade QualityGrade,
    string? QualityInspectorRemarks = null
);

public record AllocateHarvestLotStorageRequest(
    Guid StorageBinId
);

public record HarvestLotDto(
    Guid Id,
    string LotNumber,
    Guid CropSeasonId,
    string CropSeasonName,
    Guid CommodityId,
    string CommodityName,
    Guid FarmerPartyId,
    string FarmerName,
    DateTime HarvestDate,
    Guid? WeighbridgeTicketId,
    string? WeighbridgeTicketNumber,
    decimal NetWeightKg,
    decimal MoisturePercentage,
    QualityGrade QualityGrade,
    decimal AgreedPricePerKg,
    decimal TotalProcurementAmount,
    LotStatus Status,
    Guid? StorageBinId,
    string? StorageBinCode,
    string? QualityInspectorRemarks,
    string? Notes
);

// --- Storage Bin DTOs ---
public record CreateStorageBinRequest(
    string FacilityName,
    string BinCode,
    StorageType StorageType,
    decimal CapacityMT,
    decimal TargetTemperatureCelsius,
    decimal TargetHumidityPercentage,
    string? Notes = null
);

public record UpdateStorageTargetsRequest(
    decimal TargetTemperatureCelsius,
    decimal TargetHumidityPercentage
);

public record StorageBinDto(
    Guid Id,
    string FacilityName,
    string BinCode,
    StorageType StorageType,
    decimal CapacityMT,
    decimal CurrentUtilizationMT,
    decimal AvailableCapacityMT,
    decimal TargetTemperatureCelsius,
    decimal TargetHumidityPercentage,
    bool IsOperational,
    string? Notes
);

// --- Storage Environmental Log DTOs ---
public record LogStorageEnvironmentRequest(
    Guid StorageBinId,
    DateTime LogTimestamp,
    decimal RecordedTemperatureCelsius,
    decimal RecordedHumidityPercentage,
    StorageCondition ConditionStatus,
    string? Remarks = null
);

public record StorageEnvironmentalLogDto(
    Guid Id,
    Guid StorageBinId,
    string BinCode,
    DateTime LogTimestamp,
    decimal RecordedTemperatureCelsius,
    decimal RecordedHumidityPercentage,
    StorageCondition ConditionStatus,
    string? Remarks
);
