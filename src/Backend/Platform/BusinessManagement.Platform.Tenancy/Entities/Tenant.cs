using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Tenancy.Entities;

/// <summary>
/// Root tenant entity representing an organization subscriber in the SaaS platform.
/// Configurable for any business type with custom fiscal year and currency.
/// </summary>
public class Tenant : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public BusinessType BusinessType { get; private set; }
    public string BaseCurrencyCode { get; private set; } = "INR";
    public int FiscalYearStartMonth { get; private set; } = 4; // April (India standard)
    public bool IsActive { get; private set; } = true;
    public string? SubscriptionPlanId { get; private set; }
    public string ActiveModulesJson { get; private set; } = "[]";

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigation properties
    public ICollection<Branch> Branches { get; private set; } = new List<Branch>();

    // EF Core parameterless constructor
    protected Tenant() { }

    public Tenant(
        Guid id,
        string code,
        string name,
        BusinessType businessType,
        string baseCurrencyCode = "INR",
        int fiscalYearStartMonth = 4) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Tenant code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tenant name cannot be empty.", nameof(name));
        if (fiscalYearStartMonth is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(fiscalYearStartMonth), "Fiscal year start month must be between 1 and 12.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        BusinessType = businessType;
        BaseCurrencyCode = baseCurrencyCode.Trim().ToUpperInvariant();
        FiscalYearStartMonth = fiscalYearStartMonth;
        IsActive = true;
    }

    public void UpdateProfile(string name, int fiscalYearStartMonth)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tenant name cannot be empty.", nameof(name));
        if (fiscalYearStartMonth is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(fiscalYearStartMonth), "Fiscal year start month must be between 1 and 12.");

        Name = name.Trim();
        FiscalYearStartMonth = fiscalYearStartMonth;
    }

    public void SetActiveModules(string modulesJson)
    {
        ActiveModulesJson = modulesJson;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
