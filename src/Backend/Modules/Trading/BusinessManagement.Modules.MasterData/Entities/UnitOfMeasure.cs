using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Entities;

/// <summary>
/// Unit of measure (UoM) dictionary per tenant (e.g. KG, MT, BAG, PCS, MTR, LTR).
/// Enables dual-unit tracking and conversion factors across modules.
/// </summary>
public class UnitOfMeasure : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Symbol { get; private set; } = string.Empty;
    public bool IsBaseUnit { get; private set; }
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

    protected UnitOfMeasure() { }

    public UnitOfMeasure(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        string symbol,
        bool isBaseUnit = false) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Unit code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Unit name cannot be empty.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Symbol = string.IsNullOrWhiteSpace(symbol) ? Code : symbol.Trim();
        IsBaseUnit = isBaseUnit;
        IsActive = true;
    }

    public void Update(string name, string symbol, bool isBaseUnit)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Unit name cannot be empty.", nameof(name));

        Name = name.Trim();
        Symbol = string.IsNullOrWhiteSpace(symbol) ? Code : symbol.Trim();
        IsBaseUnit = isBaseUnit;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
