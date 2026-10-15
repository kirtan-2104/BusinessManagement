using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Logistics.Entities;

public class Driver : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string DriverCode { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string ContactPhone { get; private set; } = string.Empty;
    public string LicenseNumber { get; private set; } = string.Empty;
    public LicenseType LicenseType { get; private set; } = LicenseType.HeavyCommercial;
    public DateTime LicenseExpiryDate { get; private set; }

    public DriverStatus Status { get; private set; } = DriverStatus.Available;
    public Guid? CurrentTripId { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected Driver() : base(Guid.NewGuid()) { }

    public Driver(
        Guid id,
        Guid tenantId,
        string driverCode,
        string fullName,
        string contactPhone,
        string licenseNumber,
        LicenseType licenseType,
        DateTime licenseExpiryDate,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        DriverCode = driverCode;
        FullName = fullName;
        ContactPhone = contactPhone;
        LicenseNumber = licenseNumber;
        LicenseType = licenseType;
        LicenseExpiryDate = licenseExpiryDate;
        Notes = notes;
        Status = DriverStatus.Available;
    }

    public void AssignToTrip(Guid tripId)
    {
        if (Status != DriverStatus.Available)
        {
            throw new InvalidOperationException($"Driver {FullName} is not available (Status: {Status}).");
        }
        CurrentTripId = tripId;
        Status = DriverStatus.OnTrip;
    }

    public void ReleaseFromTrip()
    {
        CurrentTripId = null;
        Status = DriverStatus.Available;
    }

    public void SetStatus(DriverStatus status)
    {
        if (status != DriverStatus.OnTrip)
        {
            CurrentTripId = null;
        }
        Status = status;
    }

    public bool IsLicenseValid(DateTime asOfDate)
    {
        return LicenseExpiryDate >= asOfDate;
    }

    public void UpdateDetails(
        string fullName,
        string contactPhone,
        string licenseNumber,
        LicenseType licenseType,
        DateTime licenseExpiryDate,
        string? notes)
    {
        FullName = fullName;
        ContactPhone = contactPhone;
        LicenseNumber = licenseNumber;
        LicenseType = licenseType;
        LicenseExpiryDate = licenseExpiryDate;
        Notes = notes;
    }
}
