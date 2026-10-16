using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.AssetManagement.Entities;

/// <summary>
/// Fixed asset master record — tracks an asset throughout its lifecycle from
/// acquisition through depreciation to disposal.
/// </summary>
public class FixedAsset : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string AssetCode { get; set; } = string.Empty;   // e.g. FA-MACH-0042
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public AssetCategory Category { get; set; }
    public string? SubCategory { get; set; }
    public string? AssetGroupCode { get; set; }

    // Location & Custody
    public Guid? LocationId { get; set; }
    public string? LocationName { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public Guid? CustodianEmployeeId { get; set; }
    public string? CustodianName { get; set; }

    // Acquisition
    public DateTime PurchaseDate { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public decimal PurchaseCost { get; set; }         // Original cost
    public decimal? AdditionalCost { get; set; }      // Installation, freight etc.
    public decimal TotalCost => PurchaseCost + (AdditionalCost ?? 0m);
    public string? CurrencyCode { get; set; } = "INR";
    public decimal? ExchangeRate { get; set; } = 1m;

    // Identification
    public string? SerialNumber { get; set; }
    public string? ModelNumber { get; set; }
    public string? ManufacturerName { get; set; }
    public DateTime? WarrantyExpiry { get; set; }

    // Depreciation Setup
    public DepreciationMethod DepreciationMethod { get; set; } = DepreciationMethod.StraightLine;
    public DepreciationFrequency DepreciationFrequency { get; set; } = DepreciationFrequency.Monthly;
    public decimal DepreciationRate { get; set; }       // Annual % (SLM/WDV) or per-unit (UOP)
    public int? UsefulLifeMonths { get; set; }
    public decimal SalvageValue { get; set; }           // Residual / scrap value
    public DateTime DepreciationStartDate { get; set; }

    // Book Values
    public decimal AccumulatedDepreciation { get; set; }
    public decimal NetBookValue => TotalCost - AccumulatedDepreciation;
    public decimal? RevaluedAmount { get; set; }        // After revaluation, if any

    // Status
    public AssetStatus Status { get; set; } = AssetStatus.Active;
    public AssetCondition Condition { get; set; } = AssetCondition.New;
    public bool IsFullyDepreciated => NetBookValue <= SalvageValue;

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public List<DepreciationLedgerEntry> DepreciationLedger { get; set; } = [];
    public List<AssetMaintenanceSchedule> MaintenanceSchedules { get; set; } = [];
    public List<AssetInsurancePolicy> InsurancePolicies { get; set; } = [];
    public AssetDisposal? Disposal { get; set; }

    // ── Domain Methods ────────────────────────────────────────────────────────

    /// <summary>
    /// Calculate monthly depreciation using Straight-Line Method.
    /// Monthly = (TotalCost - SalvageValue) / UsefulLifeMonths
    /// </summary>
    public decimal CalculateSlmMonthlyDepreciation()
    {
        if (UsefulLifeMonths is null or 0 || IsFullyDepreciated)
            return 0m;
        return Math.Round((TotalCost - SalvageValue) / UsefulLifeMonths.Value, 2);
    }

    /// <summary>
    /// Calculate WDV depreciation for the period on current Net Book Value.
    /// Monthly = (NetBookValue * AnnualRate%) / 12
    /// </summary>
    public decimal CalculateWdvMonthlyDepreciation()
    {
        if (IsFullyDepreciated || NetBookValue <= SalvageValue) return 0m;
        var monthly = Math.Round(NetBookValue * (DepreciationRate / 100m) / 12m, 2);
        // Cap so NBV does not drop below salvage
        return Math.Min(monthly, NetBookValue - SalvageValue);
    }

    /// <summary>Post a depreciation charge and update book value.</summary>
    public DepreciationLedgerEntry PostDepreciation(decimal amount, int year, int month, string postedBy)
    {
        if (Status != AssetStatus.Active)
            throw new InvalidOperationException($"Cannot depreciate asset {AssetCode} — status is {Status}.");
        if (IsFullyDepreciated)
            throw new InvalidOperationException($"Asset {AssetCode} is already fully depreciated.");

        var cap = NetBookValue - SalvageValue;
        var charge = Math.Min(amount, cap);
        AccumulatedDepreciation += charge;

        return new DepreciationLedgerEntry
        {
            FixedAssetId = Id,
            Year = year,
            Month = month,
            DepreciationAmount = charge,
            AccumulatedDepreciation = AccumulatedDepreciation,
            NetBookValue = NetBookValue,
            PostedBy = postedBy,
            PostedAt = DateTime.UtcNow
        };
    }
}
