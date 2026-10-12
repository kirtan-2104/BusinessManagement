using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Tenancy.Entities;

/// <summary>
/// Operating branch / location within a tenant organization.
/// Carries its own GST number / tax identification and physical address.
/// </summary>
public class Branch : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? GstNumber { get; private set; }
    public string? AddressLine1 { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? StateCode { get; private set; } // 2-digit GST state code (e.g. "27" for Maharashtra, "24" for Gujarat)
    public string? PostalCode { get; private set; }
    public string Country { get; private set; } = "IND";
    public string? Phone { get; private set; }
    public bool IsActive { get; private set; } = true;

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
    public Tenant Tenant { get; private set; } = null!;
    public ICollection<Warehouse> Warehouses { get; private set; } = new List<Warehouse>();

    protected Branch() { }

    public Branch(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        string? gstNumber = null,
        string? state = null,
        string? stateCode = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Branch code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Branch name cannot be empty.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        GstNumber = gstNumber?.Trim().ToUpperInvariant();
        State = state?.Trim();
        StateCode = stateCode?.Trim();
        IsActive = true;
    }

    public void UpdateAddress(string? addressLine1, string? city, string? state, string? stateCode, string? postalCode, string country, string? phone)
    {
        AddressLine1 = addressLine1;
        City = city;
        State = state;
        StateCode = stateCode;
        PostalCode = postalCode;
        Country = string.IsNullOrWhiteSpace(country) ? "IND" : country;
        Phone = phone;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
