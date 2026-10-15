using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class Vehicle : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string VehicleNumber { get; private set; } = string.Empty;
    public string PlateNumber { get; private set; } = string.Empty;
    public VehicleType VehicleType { get; private set; } = VehicleType.Truck;
    public string Make { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public FuelType FuelType { get; private set; } = FuelType.Diesel;

    public decimal PayloadCapacityKg { get; private set; }
    public decimal VolumeCapacityCbm { get; private set; }
    public decimal CurrentOdometerKm { get; private set; }
    public VehicleStatus Status { get; private set; } = VehicleStatus.Available;

    public DateTime? InsuranceExpiryDate { get; private set; }
    public DateTime? FitnessCertificateExpiryDate { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected Vehicle() : base(Guid.NewGuid()) { }

    public Vehicle(
        Guid id,
        Guid tenantId,
        string vehicleNumber,
        string plateNumber,
        VehicleType vehicleType,
        string make,
        string model,
        int year,
        FuelType fuelType,
        decimal payloadCapacityKg,
        decimal volumeCapacityCbm,
        decimal currentOdometerKm,
        DateTime? insuranceExpiryDate = null,
        DateTime? fitnessCertificateExpiryDate = null,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        VehicleNumber = vehicleNumber;
        PlateNumber = plateNumber;
        VehicleType = vehicleType;
        Make = make;
        Model = model;
        Year = year;
        FuelType = fuelType;
        PayloadCapacityKg = payloadCapacityKg;
        VolumeCapacityCbm = volumeCapacityCbm;
        CurrentOdometerKm = currentOdometerKm;
        InsuranceExpiryDate = insuranceExpiryDate;
        FitnessCertificateExpiryDate = fitnessCertificateExpiryDate;
        Notes = notes;
        Status = VehicleStatus.Available;
    }

    public void Dispatch()
    {
        if (Status == VehicleStatus.InMaintenance)
        {
            throw new InvalidOperationException($"Cannot dispatch vehicle {VehicleNumber} while under maintenance.");
        }
        Status = VehicleStatus.Dispatched;
    }

    public void ReturnFromTrip(decimal newOdometerKm)
    {
        if (newOdometerKm > CurrentOdometerKm)
        {
            CurrentOdometerKm = newOdometerKm;
        }
        Status = VehicleStatus.Available;
    }

    public void SendToMaintenance()
    {
        Status = VehicleStatus.InMaintenance;
    }

    public void ReleaseFromMaintenance()
    {
        Status = VehicleStatus.Available;
    }

    public void UpdateOdometer(decimal odometerKm)
    {
        if (odometerKm > CurrentOdometerKm)
        {
            CurrentOdometerKm = odometerKm;
        }
    }

    public void UpdateCompliance(DateTime? insuranceExpiry, DateTime? fitnessExpiry)
    {
        InsuranceExpiryDate = insuranceExpiry;
        FitnessCertificateExpiryDate = fitnessExpiry;
    }

    public void UpdateDetails(
        string plateNumber,
        VehicleType vehicleType,
        string make,
        string model,
        int year,
        FuelType fuelType,
        decimal payloadCapacityKg,
        decimal volumeCapacityCbm,
        string? notes)
    {
        PlateNumber = plateNumber;
        VehicleType = vehicleType;
        Make = make;
        Model = model;
        Year = year;
        FuelType = fuelType;
        PayloadCapacityKg = payloadCapacityKg;
        VolumeCapacityCbm = volumeCapacityCbm;
        Notes = notes;
    }
}
