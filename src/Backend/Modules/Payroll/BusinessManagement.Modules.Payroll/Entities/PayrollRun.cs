using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payroll.Entities;

/// <summary>Payroll run for a specific month — covers all employees.</summary>
public class PayrollRun : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string RunNumber { get; set; } = string.Empty;   // e.g. PR-2026-06
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName => new DateTime(Year, Month, 1).ToString("MMMM yyyy");

    public PayFrequency Frequency { get; set; } = PayFrequency.Monthly;
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;

    // Totals
    public decimal TotalGrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNetPayable { get; set; }
    public decimal TotalEmployerPfContribution { get; set; }
    public decimal TotalEmployerEsiContribution { get; set; }
    public decimal TotalTdsDeducted { get; set; }
    public int EmployeeCount { get; set; }

    public string? Remarks { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? PaidAt { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public List<EmployeePayslip> Payslips { get; set; } = [];

    // Domain
    public void Approve(string approvedBy)
    {
        if (Status != PayrollRunStatus.Processing)
            throw new InvalidOperationException($"Payroll run {RunNumber} must be in Processing state to approve.");
        Status = PayrollRunStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = DateTime.UtcNow;
    }

    public void MarkPaid()
    {
        if (Status != PayrollRunStatus.Approved)
            throw new InvalidOperationException($"Payroll run {RunNumber} must be Approved before marking Paid.");
        Status = PayrollRunStatus.Paid;
        PaidAt = DateTime.UtcNow;
    }

    public void Reverse(string reason)
    {
        if (Status == PayrollRunStatus.Reversed)
            throw new InvalidOperationException($"Payroll run {RunNumber} is already reversed.");
        Status = PayrollRunStatus.Reversed;
        Remarks = $"REVERSED: {reason}";
    }
}

/// <summary>Individual payslip generated for an employee in a payroll run.</summary>
public class EmployeePayslip : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid PayrollRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string? Designation { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }

    // Attendance for the month
    public int WorkingDays { get; set; }
    public decimal PaidDays { get; set; }
    public int AbsentDays { get; set; }
    public int LeaveDays { get; set; }
    public int LopDays { get; set; }       // Loss of Pay

    // Salary basis
    public decimal GrossMonthlySalary { get; set; }    // Per structure assignment
    public decimal DailyRate => WorkingDays > 0 ? Math.Round(GrossMonthlySalary / WorkingDays, 4) : 0m;

    // Earnings breakdown (JSON serialized list)
    public decimal BasicPay { get; set; }
    public decimal Hra { get; set; }
    public decimal SpecialAllowance { get; set; }
    public decimal OtherEarnings { get; set; }
    public decimal GrossEarnings { get; set; }

    // Deductions breakdown
    public decimal EmployeePf { get; set; }      // 12% of PF Wage (capped at ₹1,800)
    public decimal EmployerPf { get; set; }      // Employer share (not deducted from employee)
    public decimal EmployeeEsi { get; set; }     // 0.75% of ESI Wage
    public decimal EmployerEsi { get; set; }     // 3.25% employer share
    public decimal ProfessionalTax { get; set; }
    public decimal TdsDeducted { get; set; }
    public decimal LopDeduction { get; set; }    // LOP days * daily rate
    public decimal OtherDeductions { get; set; }
    public decimal TotalDeductions { get; set; }

    public decimal NetPayable { get; set; }

    // Bank payment
    public string? BankAccountNumber { get; set; }
    public string? BankIfscCode { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime? PaymentDate { get; set; }

    public PayslipStatus PayslipStatus { get; set; } = PayslipStatus.Generated;
    public string? Remarks { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public PayrollRun? PayrollRun { get; set; }
    public Employee? Employee { get; set; }

    // ── Domain ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Compute Loss-of-Pay deduction.
    /// LOP = (GrossMonthlySalary / WorkingDays) * LopDays
    /// </summary>
    public decimal ComputeLopDeduction()
    {
        if (WorkingDays == 0 || LopDays == 0) return 0m;
        return Math.Round((GrossMonthlySalary / WorkingDays) * LopDays, 2);
    }

    /// <summary>
    /// Compute Employee PF: 12% of Basic Pay, capped at ₹1,800/month
    /// (based on ₹15,000 PF wage ceiling).
    /// </summary>
    public decimal ComputeEmployeePf(decimal pfWage)
    {
        var pf = Math.Round(pfWage * 0.12m, 2);
        return Math.Min(pf, 1800m);   // Statutory ceiling
    }

    /// <summary>
    /// Compute ESI: 0.75% employee share; 3.25% employer share.
    /// Applicable when gross wage ≤ ₹21,000/month.
    /// </summary>
    public (decimal employeeEsi, decimal employerEsi) ComputeEsi(decimal esiWage)
    {
        if (esiWage > 21000m) return (0m, 0m);  // Above ESI threshold
        return (Math.Round(esiWage * 0.0075m, 2),
                Math.Round(esiWage * 0.0325m, 2));
    }
}
