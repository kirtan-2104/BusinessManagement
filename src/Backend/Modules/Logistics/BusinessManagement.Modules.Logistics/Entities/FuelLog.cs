using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class FuelLog : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid VehicleId { get; private set; }
    public string VehicleNumber { get; private set; } = string.Empty;

    public Guid DriverId { get; private set; }
    public string DriverName { get; private set; } = string.Empty;

    public Guid? TripId { get; private set; }
    public DateTime LogDate { get; private set; }

    public decimal FuelQuantityLiters { get; private set; }
    public decimal RatePerLiter { get; private set; }
    public decimal TotalCost { get; private set; }
    public decimal OdometerKm { get; private set; }

    public string FuelStationName { get; private set; } = string.Empty;
    public string? ReceiptNumber { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected FuelLog() : base(Guid.NewGuid()) { }

    public FuelLog(
        Guid id,
        Guid tenantId,
        Guid vehicleId,
        string vehicleNumber,
        Guid driverId,
        string driverName,
        DateTime logDate,
        decimal fuelQuantityLiters,
        decimal ratePerLiter,
        decimal odometerKm,
        string fuelStationName,
        string? receiptNumber = null,
        Guid? tripId = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        VehicleId = vehicleId;
        VehicleNumber = vehicleNumber;
        DriverId = driverId;
        DriverName = driverName;
        LogDate = logDate;
        FuelQuantityLiters = fuelQuantityLiters;
        RatePerLiter = ratePerLiter;
        TotalCost = Math.Round(fuelQuantityLiters * ratePerLiter, 2, MidpointRounding.AwayFromZero);
        OdometerKm = odometerKm;
        FuelStationName = fuelStationName;
        ReceiptNumber = receiptNumber;
        TripId = tripId;
    }
}
