using BusinessManagement.Modules.Payroll.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Payroll;

/// <summary>
/// Tests for statutory computation domain methods:
/// PF, ESI, LOP, TDS (New & Old Regime), and payroll run lifecycle.
/// </summary>
public class PayrollStatutoryComputationTests
{
    // ─── PF Computation ───────────────────────────────────────────────────────

    [Fact]
    public void ComputeEmployeePf_BelowCeiling_ShouldReturn12PercentOfPfWage()
    {
        // Basic of ₹10,000 → PF = 12% = ₹1,200 (below ₹1,800 cap)
        var payslip = new EmployeePayslip { WorkingDays = 26 };
        var result = payslip.ComputeEmployeePf(10000m);
        Assert.Equal(1200m, result);
    }

    [Fact]
    public void ComputeEmployeePf_AboveCeiling_ShouldCapAt1800()
    {
        // Basic of ₹20,000 → 12% = ₹2,400 → capped at ₹1,800
        var payslip = new EmployeePayslip { WorkingDays = 26 };
        var result = payslip.ComputeEmployeePf(20000m);
        Assert.Equal(1800m, result);
    }

    [Fact]
    public void ComputeEmployeePf_ExactlyAtCeiling_ShouldReturn1800()
    {
        // Basic = ₹15,000 → 12% = ₹1,800 (exactly at ceiling)
        var payslip = new EmployeePayslip { WorkingDays = 26 };
        var result = payslip.ComputeEmployeePf(15000m);
        Assert.Equal(1800m, result);
    }

    // ─── ESI Computation ──────────────────────────────────────────────────────

    [Fact]
    public void ComputeEsi_GrossWithinThreshold_ShouldReturnCorrectShares()
    {
        // Gross = ₹15,000 → Employee: 0.75% = ₹112.50, Employer: 3.25% = ₹487.50
        var payslip = new EmployeePayslip { WorkingDays = 26 };
        var (empEsi, empEmployer) = payslip.ComputeEsi(15000m);
        Assert.Equal(112.50m, empEsi);
        Assert.Equal(487.50m, empEmployer);
    }

    [Fact]
    public void ComputeEsi_ExactlyAtThreshold_ShouldApplyEsi()
    {
        // Gross = ₹21,000 → applies ESI
        var payslip = new EmployeePayslip { WorkingDays = 26 };
        var (empEsi, empEmployer) = payslip.ComputeEsi(21000m);
        Assert.Equal(157.50m, empEsi);  // 21000 * 0.0075
        Assert.True(empEmployer > 0m);
    }

    [Fact]
    public void ComputeEsi_GrossAboveThreshold_ShouldReturnZero()
    {
        // Gross = ₹21,001 → above ESI ceiling, no contribution
        var payslip = new EmployeePayslip { WorkingDays = 26 };
        var (empEsi, empEmployer) = payslip.ComputeEsi(21001m);
        Assert.Equal(0m, empEsi);
        Assert.Equal(0m, empEmployer);
    }

    // ─── LOP Computation ──────────────────────────────────────────────────────

    [Fact]
    public void ComputeLopDeduction_TwoDaysLop_ShouldDeductCorrectly()
    {
        // Gross = ₹26,000, 26 working days, 2 LOP days
        // Daily rate = 26000/26 = 1000; LOP = 1000*2 = 2000
        var payslip = new EmployeePayslip
        {
            GrossMonthlySalary = 26000m,
            WorkingDays = 26,
            LopDays = 2
        };
        var lop = payslip.ComputeLopDeduction();
        Assert.Equal(2000m, lop);
    }

    [Fact]
    public void ComputeLopDeduction_ZeroLopDays_ShouldReturnZero()
    {
        var payslip = new EmployeePayslip
        {
            GrossMonthlySalary = 30000m,
            WorkingDays = 26,
            LopDays = 0
        };
        Assert.Equal(0m, payslip.ComputeLopDeduction());
    }

    // ─── TDS New Regime ───────────────────────────────────────────────────────

    [Fact]
    public void TdsNewRegime_IncomeBelow300K_ShouldBeZero()
    {
        var tax = TdsProjection.ComputeNewRegimeTax(250000m);
        Assert.Equal(0m, tax);
    }

    [Fact]
    public void TdsNewRegime_IncomeBetween300K_700K_ShouldApply5Percent()
    {
        // Taxable 5,00,000 → slab 3L-7L: 5% on 2,00,000 = ₹10,000
        // Rebate u/s 87A applies (income ≤ 7L) → tax = 0
        var tax = TdsProjection.ComputeNewRegimeTax(500000m);
        Assert.Equal(0m, tax);  // 87A rebate kicks in
    }

    [Fact]
    public void TdsNewRegime_IncomeAbove700K_ShouldTaxWithCess()
    {
        // 8,00,000 income
        // 3L–7L: 5% on 4L = 20,000
        // 7L–10L: 10% on 1L = 10,000
        // Total = 30,000; + 4% cess = 31,200; no 87A (above 7L)
        var tax = TdsProjection.ComputeNewRegimeTax(800000m);
        Assert.Equal(Math.Round(30000m * 1.04m, 2), tax);
    }

    [Fact]
    public void TdsNewRegime_Income1500000_ShouldApplyAllSlabs()
    {
        // 15,00,000 → full slab computation
        // 3-7L: 5% on 4L = 20,000
        // 7-10L: 10% on 3L = 30,000
        // 10-12L: 15% on 2L = 30,000
        // 12-15L: 20% on 3L = 60,000
        // Total = 1,40,000 + 4% cess = 1,45,600
        var tax = TdsProjection.ComputeNewRegimeTax(1500000m);
        Assert.Equal(145600m, tax);
    }

    // ─── TDS Old Regime ───────────────────────────────────────────────────────

    [Fact]
    public void TdsOldRegime_IncomeBelow250K_ShouldBeZero()
    {
        var tax = TdsProjection.ComputeOldRegimeTax(200000m);
        Assert.Equal(0m, tax);
    }

    [Fact]
    public void TdsOldRegime_IncomeBetween250K_500K_ShouldApplyRebate()
    {
        // 4,00,000 → 5% on 1.5L = 7,500 → 87A rebate (income ≤ 5L) → 0
        var tax = TdsProjection.ComputeOldRegimeTax(400000m);
        Assert.Equal(0m, tax);
    }

    [Fact]
    public void TdsOldRegime_Income800000_ShouldApplyCorrectSlabs()
    {
        // 8,00,000 old regime:
        // 2.5–5L: 5% on 2.5L = 12,500
        // 5–8L: 20% on 3L = 60,000
        // Total = 72,500 + 4% cess = 75,400
        var tax = TdsProjection.ComputeOldRegimeTax(800000m);
        Assert.Equal(Math.Round(72500m * 1.04m, 2), tax);
    }

    // ─── Payroll Run Lifecycle ────────────────────────────────────────────────

    [Fact]
    public void PayrollRun_Approve_ShouldTransitionToApproved()
    {
        var run = new PayrollRun { RunNumber = "PR-2026-06", Status = PayrollRunStatus.Processing };
        run.Approve("admin@company.com");
        Assert.Equal(PayrollRunStatus.Approved, run.Status);
        Assert.Equal("admin@company.com", run.ApprovedBy);
        Assert.NotNull(run.ApprovedAt);
    }

    [Fact]
    public void PayrollRun_ApproveFromDraft_ShouldThrow()
    {
        var run = new PayrollRun { RunNumber = "PR-2026-06", Status = PayrollRunStatus.Draft };
        Assert.Throws<InvalidOperationException>(() => run.Approve("admin"));
    }

    [Fact]
    public void PayrollRun_MarkPaid_ShouldTransitionToPaid()
    {
        var run = new PayrollRun { RunNumber = "PR-2026-06", Status = PayrollRunStatus.Approved };
        run.MarkPaid();
        Assert.Equal(PayrollRunStatus.Paid, run.Status);
        Assert.NotNull(run.PaidAt);
    }

    [Fact]
    public void PayrollRun_Reverse_ShouldMarkAsReversed()
    {
        var run = new PayrollRun { RunNumber = "PR-2026-06", Status = PayrollRunStatus.Paid };
        run.Reverse("Duplicate run — incorrect data");
        Assert.Equal(PayrollRunStatus.Reversed, run.Status);
        Assert.Contains("REVERSED", run.Remarks ?? "");
    }

    // ─── Monthly Attendance Summary ───────────────────────────────────────────

    [Fact]
    public void MonthlyAttendanceSummary_PaidDays_ShouldComputeCorrectly()
    {
        var summary = new MonthlyAttendanceSummary
        {
            PresentDays = 20,
            LeaveDays = 2,
            PublicHolidays = 1,
            HalfDays = 2
        };
        // PaidDays = 20 + 2 + 1 + (2 * 0.5) = 24
        Assert.Equal(24m, summary.PaidDays);
    }

    [Fact]
    public void Employee_ServiceMonths_ShouldCalculateFromJoiningDate()
    {
        var emp = new Employee { JoiningDate = DateTime.Today.AddMonths(-18) };
        Assert.True(emp.ServiceMonths >= 17 && emp.ServiceMonths <= 19);
    }

    [Fact]
    public void Employee_FullName_WithMiddleName_ShouldIncludeAllParts()
    {
        var emp = new Employee { FirstName = "Rajesh", MiddleName = "Kumar", LastName = "Sharma" };
        Assert.Equal("Rajesh Kumar Sharma", emp.FullName);
    }

    [Fact]
    public void Employee_FullName_WithoutMiddleName_ShouldOmitIt()
    {
        var emp = new Employee { FirstName = "Priya", LastName = "Patel" };
        Assert.Equal("Priya Patel", emp.FullName);
    }
}
