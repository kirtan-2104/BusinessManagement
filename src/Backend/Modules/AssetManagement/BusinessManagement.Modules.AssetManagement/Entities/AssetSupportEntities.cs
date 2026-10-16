using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.AssetManagement.Entities;

/// <summary>Immutable depreciation ledger entry — one per period per asset.</summary>
public class DepreciationLedgerEntry : BaseEntity
{
    public Guid FixedAssetId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal DepreciationAmount { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public decimal NetBookValue { get; set; }
    public string PostedBy { get; set; } = string.Empty;
    public DateTime PostedAt { get; set; }
    public bool IsReversed { get; set; }

    // Navigation
    public FixedAsset? FixedAsset { get; set; }
}

/// <summary>Scheduled or completed maintenance activity for a fixed asset.</summary>
public class AssetMaintenanceSchedule : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid FixedAssetId { get; set; }
    public string MaintenanceNumber { get; set; } = string.Empty;   // e.g. MNT-2026-0012

    public MaintenanceType Type { get; set; }
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;

    public DateTime ScheduledDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string? VendorName { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public string? WorkOrderNumber { get; set; }
    public string? Description { get; set; }
    public string? CompletionNotes { get; set; }
    public DateTime? NextMaintenanceDue { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public FixedAsset? FixedAsset { get; set; }

    // Domain
    public void Complete(decimal actualCost, string notes, DateTime? nextDue = null)
    {
        if (Status == MaintenanceStatus.Completed)
            throw new InvalidOperationException($"Maintenance {MaintenanceNumber} is already completed.");
        Status = MaintenanceStatus.Completed;
        ActualCost = actualCost;
        CompletionNotes = notes;
        CompletedDate = DateTime.UtcNow;
        NextMaintenanceDue = nextDue;
    }
}

/// <summary>Insurance policy linked to a fixed asset.</summary>
public class AssetInsurancePolicy : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid FixedAssetId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public string InsurerName { get; set; } = string.Empty;
    public string PolicyType { get; set; } = string.Empty;   // e.g. "Comprehensive", "Fire & Theft"
    public decimal SumInsured { get; set; }
    public decimal AnnualPremium { get; set; }
    public DateTime PolicyStartDate { get; set; }
    public DateTime PolicyEndDate { get; set; }
    public InsurancePolicyStatus Status { get; set; } = InsurancePolicyStatus.Active;
    public bool IsRenewed { get; set; }
    public Guid? RenewedToPolicyId { get; set; }

    public bool IsExpiredAsOf(DateTime date) => PolicyEndDate < date;
    public int DaysToExpiry => Math.Max(0, (PolicyEndDate - DateTime.Today).Days);

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public FixedAsset? FixedAsset { get; set; }
}

/// <summary>Asset disposal record — covers sale, scrap, write-off, donation.</summary>
public class AssetDisposal : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid FixedAssetId { get; set; }
    public string DisposalNumber { get; set; } = string.Empty;  // e.g. DSP-2026-0003
    public DisposalType DisposalType { get; set; }
    public DisposalStatus Status { get; set; } = DisposalStatus.Pending;
    public DateTime DisposalDate { get; set; }

    public decimal NetBookValueAtDisposal { get; set; }   // NBV on disposal date
    public decimal? SaleProceeds { get; set; }            // Actual sale value
    public decimal? ScrapValue { get; set; }

    /// <summary>
    /// Gain/(Loss) on disposal = Proceeds - NBV.
    /// Positive = gain; Negative = loss.
    /// </summary>
    public decimal GainOrLossOnDisposal =>
        (SaleProceeds ?? ScrapValue ?? 0m) - NetBookValueAtDisposal;

    public string? BuyerName { get; set; }
    public string? BuyerContact { get; set; }
    public string? Remarks { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public FixedAsset? FixedAsset { get; set; }

    // Domain
    public void Approve(string approvedBy)
    {
        if (Status != DisposalStatus.Pending)
            throw new InvalidOperationException($"Disposal {DisposalNumber} is not in Pending state.");
        Status = DisposalStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Complete()
    {
        if (Status != DisposalStatus.Approved)
            throw new InvalidOperationException($"Disposal {DisposalNumber} must be Approved before completing.");
        Status = DisposalStatus.Completed;
    }
}
