using BusinessManagement.Modules.Logistics.Entities;

namespace BusinessManagement.Modules.Logistics.DTOs;

// --- Vehicle DTOs ---
public record CreateVehicleRequest(
    string VehicleNumber,
    string PlateNumber,
    VehicleType VehicleType,
    string Make,
    string Model,
    int Year,
    FuelType FuelType,
    decimal PayloadCapacityKg,
    decimal VolumeCapacityCbm,
    decimal CurrentOdometerKm,
    DateTime? InsuranceExpiryDate = null,
    DateTime? FitnessCertificateExpiryDate = null,
    string? Notes = null
);

public record UpdateVehicleRequest(
    string PlateNumber,
    VehicleType VehicleType,
    string Make,
    string Model,
    int Year,
    FuelType FuelType,
    decimal PayloadCapacityKg,
    decimal VolumeCapacityCbm,
    string? Notes = null
);

public record VehicleDto(
    Guid Id,
    string VehicleNumber,
    string PlateNumber,
    VehicleType VehicleType,
    string Make,
    string Model,
    int Year,
    FuelType FuelType,
    decimal PayloadCapacityKg,
    decimal VolumeCapacityCbm,
    decimal CurrentOdometerKm,
    VehicleStatus Status,
    DateTime? InsuranceExpiryDate,
    DateTime? FitnessCertificateExpiryDate,
    string? Notes
);

// --- Driver DTOs ---
public record CreateDriverRequest(
    string DriverCode,
    string FullName,
    string ContactPhone,
    string LicenseNumber,
    LicenseType LicenseType,
    DateTime LicenseExpiryDate,
    string? Notes = null
);

public record UpdateDriverRequest(
    string FullName,
    string ContactPhone,
    string LicenseNumber,
    LicenseType LicenseType,
    DateTime LicenseExpiryDate,
    string? Notes = null
);

public record DriverDto(
    Guid Id,
    string DriverCode,
    string FullName,
    string ContactPhone,
    string LicenseNumber,
    LicenseType LicenseType,
    DateTime LicenseExpiryDate,
    DriverStatus Status,
    Guid? CurrentTripId,
    string? Notes
);

// --- Consignment DTOs ---
public record CreateConsignmentRequest(
    string ConsignmentNumber,
    Guid ConsignorPartyId,
    string ConsignorName,
    string OriginAddress,
    Guid ConsigneePartyId,
    string ConsigneeName,
    string DestinationAddress,
    string CargoDescription,
    decimal WeightKg,
    decimal VolumeCbm,
    decimal DeclaredValue,
    Guid? SalesOrderId = null,
    Guid? DeliveryNoteId = null
);

public record ConsignmentDto(
    Guid Id,
    string ConsignmentNumber,
    Guid? TripId,
    Guid ConsignorPartyId,
    string ConsignorName,
    string OriginAddress,
    Guid ConsigneePartyId,
    string ConsigneeName,
    string DestinationAddress,
    string CargoDescription,
    decimal WeightKg,
    decimal VolumeCbm,
    decimal DeclaredValue,
    Guid? SalesOrderId,
    Guid? DeliveryNoteId,
    bool IsDelivered,
    DateTime? DeliveredAt
);

// --- Trip Stop DTOs ---
public record CreateTripStopRequest(
    int StopSequence,
    StopType StopType,
    string LocationName,
    string Address,
    DateTime? ScheduledArrival = null,
    DateTime? ScheduledDeparture = null,
    string? Notes = null
);

public record TripStopDto(
    Guid Id,
    Guid TripId,
    int StopSequence,
    StopType StopType,
    string LocationName,
    string Address,
    DateTime? ScheduledArrival,
    DateTime? ScheduledDeparture,
    DateTime? ActualArrival,
    DateTime? ActualDeparture,
    StopStatus Status,
    string? Notes
);

// --- Trip DTOs ---
public record CreateTripRequest(
    Guid VehicleId,
    Guid DriverId,
    string OriginLocation,
    string DestinationLocation,
    DateTime EstimatedDepartureDate,
    DateTime EstimatedArrivalDate,
    string? RouteNotes = null,
    List<CreateTripStopRequest>? Stops = null,
    List<Guid>? ConsignmentIds = null
);

public record DispatchTripRequest(
    decimal StartOdometer,
    DateTime DepartureTime
);

public record RecordProofOfDeliveryRequest(
    string ReceiverName,
    string? ReceiverPhone = null,
    DateTime? DeliveredAt = null,
    string? SignatureUrl = null,
    string? Remarks = null
);

public record CompleteTripRequest(
    decimal EndOdometer,
    DateTime CompletionTime
);

public record TripDto(
    Guid Id,
    string TripNumber,
    Guid VehicleId,
    string VehicleNumber,
    Guid DriverId,
    string DriverName,
    TripStatus Status,
    DateTime EstimatedDepartureDate,
    DateTime? ActualDepartureDate,
    DateTime EstimatedArrivalDate,
    DateTime? ActualArrivalDate,
    decimal StartOdometerKm,
    decimal EndOdometerKm,
    decimal TotalDistanceKm,
    string OriginLocation,
    string DestinationLocation,
    string? RouteNotes,
    bool IsPodConfirmed,
    string? PodReceiverName,
    string? PodReceiverPhone,
    DateTime? PodDeliveredAt,
    string? PodSignatureUrl,
    string? PodRemarks,
    decimal TotalCargoWeightKg,
    decimal TotalCargoVolumeCbm,
    List<TripStopDto> Stops,
    List<ConsignmentDto> Consignments
);

// --- Freight Billing DTOs ---
public record CreateFreightInvoiceRequest(
    Guid TripId,
    Guid CustomerPartyId,
    string CustomerName,
    DateTime InvoiceDate,
    decimal BaseFreightRate,
    decimal FuelSurcharge = 0,
    decimal TollCharges = 0,
    decimal LoadingUnloadingCharges = 0,
    decimal DetentionCharges = 0,
    string? Notes = null
);

public record FreightInvoiceDto(
    Guid Id,
    string InvoiceNumber,
    Guid TripId,
    string TripNumber,
    Guid CustomerPartyId,
    string CustomerName,
    DateTime InvoiceDate,
    decimal BaseFreightRate,
    decimal FuelSurcharge,
    decimal TollCharges,
    decimal LoadingUnloadingCharges,
    decimal DetentionCharges,
    decimal TotalFreightAmount,
    bool IsInvoiced,
    Guid? SalesInvoiceId,
    string? Notes
);

// --- Fuel & Maintenance DTOs ---
public record LogFuelRequest(
    Guid VehicleId,
    Guid DriverId,
    DateTime LogDate,
    decimal FuelQuantityLiters,
    decimal RatePerLiter,
    decimal OdometerKm,
    string FuelStationName,
    string? ReceiptNumber = null,
    Guid? TripId = null
);

public record FuelLogDto(
    Guid Id,
    Guid VehicleId,
    string VehicleNumber,
    Guid DriverId,
    string DriverName,
    Guid? TripId,
    DateTime LogDate,
    decimal FuelQuantityLiters,
    decimal RatePerLiter,
    decimal TotalCost,
    decimal OdometerKm,
    string FuelStationName,
    string? ReceiptNumber
);

public record LogFleetMaintenanceRequest(
    Guid VehicleId,
    DateTime MaintenanceDate,
    string ServiceType,
    decimal Cost,
    decimal OdometerKm,
    string ServiceProviderName,
    string? InvoiceNumber = null,
    string? Description = null
);

public record FleetMaintenanceRecordDto(
    Guid Id,
    Guid VehicleId,
    string VehicleNumber,
    DateTime MaintenanceDate,
    string ServiceType,
    decimal Cost,
    decimal OdometerKm,
    string ServiceProviderName,
    string? InvoiceNumber,
    string? Description
);
