using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payroll.Entities;

/// <summary>TDS projection for an employee for a financial year under the chosen regime.</summary>
public class TdsProjection : BaseEntity, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public int FinancialYear { get; set; }     // e.g. 2026 for FY 2026-27
    public TdsRegime Regime { get; set; }

    public decimal ProjectedGrossIncome { get; set; }
    public decimal StandardDeduction { get; set; } = 75000m;   // FY2025-26 onwards
    public decimal HraExemption { get; set; }
    public decimal Section80C { get; set; }        // PF, LIC, ELSS, PPF etc.
    public decimal Section80D { get; set; }        // Medical insurance
    public decimal OtherDeductions { get; set; }
    public decimal TaxableIncome => Math.Max(0m,
        ProjectedGrossIncome - StandardDeduction - HraExemption - Section80C - Section80D - OtherDeductions);

    public decimal TotalTaxLiability { get; set; }
    public decimal TaxAlreadyDeducted { get; set; }
    public decimal RemainingTaxToDeduct => Math.Max(0m, TotalTaxLiability - TaxAlreadyDeducted);
    public decimal MonthlytdsRequired { get; set; }   // Computed: remaining / remaining months

    public DateTime LastUpdated { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    // Navigation
    public Employee? Employee { get; set; }

    // ── Domain ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Compute income tax under New Regime slabs (FY 2024-25 onwards after Budget 2024).
    /// Up to 3L: Nil | 3-7L: 5% | 7-10L: 10% | 10-12L: 15% | 12-15L: 20% | Above 15L: 30%
    /// Surcharge and cess added separately.
    /// </summary>
    public static decimal ComputeNewRegimeTax(decimal taxableIncome)
    {
        if (taxableIncome <= 300000m) return 0m;

        decimal tax = 0m;
        var slabs = new[]
        {
            (300000m, 700000m, 0.05m),
            (700000m, 1000000m, 0.10m),
            (1000000m, 1200000m, 0.15m),
            (1200000m, 1500000m, 0.20m),
            (1500000m, decimal.MaxValue, 0.30m)
        };

        foreach (var (from, to, rate) in slabs)
        {
            if (taxableIncome <= from) break;
            var slabIncome = Math.Min(taxableIncome, to) - from;
            tax += slabIncome * rate;
        }

        // Health & Education Cess: 4%
        tax = Math.Round(tax * 1.04m, 2);

        // Rebate u/s 87A for income ≤ 7,00,000 under new regime
        if (taxableIncome <= 700000m)
            tax = 0m;

        return tax;
    }

    /// <summary>
    /// Compute income tax under Old Regime slabs.
    /// Up to 2.5L: Nil | 2.5-5L: 5% | 5-10L: 20% | Above 10L: 30%
    /// </summary>
    public static decimal ComputeOldRegimeTax(decimal taxableIncome)
    {
        if (taxableIncome <= 250000m) return 0m;

        decimal tax = 0m;
        var slabs = new[]
        {
            (250000m, 500000m, 0.05m),
            (500000m, 1000000m, 0.20m),
            (1000000m, decimal.MaxValue, 0.30m)
        };

        foreach (var (from, to, rate) in slabs)
        {
            if (taxableIncome <= from) break;
            var slabIncome = Math.Min(taxableIncome, to) - from;
            tax += slabIncome * rate;
        }

        // Rebate u/s 87A for income ≤ 5,00,000
        if (taxableIncome <= 500000m)
            tax = 0m;

        // Health & Education Cess: 4%
        tax = Math.Round(tax * 1.04m, 2);
        return tax;
    }
}

/// <summary>Statutory return filing record (PF challan, ESI challan, PT challan, TDS return).</summary>
public class StatutoryReturn : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public StatutoryReturnType ReturnType { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Amount { get; set; }
    public StatutoryReturnStatus Status { get; set; } = StatutoryReturnStatus.Pending;
    public string? ChallanNumber { get; set; }
    public string? ReferenceNumber { get; set; }
    public DateTime? FiledOn { get; set; }
    public DateTime? DueDate { get; set; }
    public bool IsLate => DueDate.HasValue && FiledOn.HasValue && FiledOn.Value > DueDate.Value;
    public decimal? PenaltyAmount { get; set; }
    public string? Remarks { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public void MarkFiled(string challanNumber, string referenceNumber)
    {
        if (Status == StatutoryReturnStatus.Filed)
            throw new InvalidOperationException("Return is already filed.");
        Status = StatutoryReturnStatus.Filed;
        ChallanNumber = challanNumber;
        ReferenceNumber = referenceNumber;
        FiledOn = DateTime.UtcNow;
    }
}
