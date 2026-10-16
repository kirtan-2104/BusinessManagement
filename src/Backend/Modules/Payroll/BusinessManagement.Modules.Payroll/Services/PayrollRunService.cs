using BusinessManagement.Modules.Payroll.DTOs;
using BusinessManagement.Modules.Payroll.Entities;
using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payroll.Services;

public interface IPayrollRunService
{
    Task<ApiResponse<PayrollRunSummaryDto>> InitiatePayrollRunAsync(InitiatePayrollRunRequest request);
    Task<ApiResponse<PayrollRunSummaryDto>> GetPayrollRunAsync(Guid id);
    Task<ApiResponse<IEnumerable<PayrollRunSummaryDto>>> ListPayrollRunsAsync(int? year = null);
    Task<ApiResponse<IEnumerable<PayslipDto>>> GetPayslipsForRunAsync(Guid runId);
    Task<ApiResponse<PayslipDto>> GetPayslipAsync(Guid payslipId);
    Task<ApiResponse<bool>> ApprovePayrollRunAsync(Guid runId);
    Task<ApiResponse<bool>> MarkPayrollPaidAsync(Guid runId);
    Task<ApiResponse<bool>> ReversePayrollRunAsync(Guid runId, string reason);
}

public class PayrollRunService : IPayrollRunService
{
    private readonly PayrollDbContext _db;
    private readonly ITenantContext _tenant;

    public PayrollRunService(PayrollDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<PayrollRunSummaryDto>> InitiatePayrollRunAsync(InitiatePayrollRunRequest request)
    {
        var runNumber = $"PR-{request.Year}-{request.Month:D2}";
        var exists = await _db.PayrollRuns.AnyAsync(r =>
            r.TenantId == _tenant.TenantId && r.RunNumber == runNumber);
        if (exists)
            return ApiResponse<PayrollRunSummaryDto>.Fail($"Payroll run {runNumber} already exists.");

        // Get all active employees with salary assignments
        var assignments = await _db.SalaryStructureAssignments
            .Include(a => a.Employee)
            .Include(a => a.SalaryStructure).ThenInclude(s => s!.Components)
            .Where(a => a.EffectiveTo == null || a.EffectiveTo >= new DateTime(request.Year, request.Month, 1))
            .ToListAsync();

        // Get monthly attendance summaries
        var summaries = await _db.MonthlyAttendanceSummaries
            .Where(s => s.Year == request.Year && s.Month == request.Month)
            .ToDictionaryAsync(s => s.EmployeeId);

        var run = new PayrollRun
        {
            TenantId = _tenant.TenantId,
            RunNumber = runNumber,
            Year = request.Year,
            Month = request.Month,
            Status = PayrollRunStatus.Processing,
            Remarks = request.Remarks,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };

        var payslips = new List<EmployeePayslip>();

        foreach (var assignment in assignments)
        {
            if (assignment.Employee?.Status != EmploymentStatus.Active) continue;

            summaries.TryGetValue(assignment.EmployeeId, out var attendance);

            var daysInMonth = DateTime.DaysInMonth(request.Year, request.Month);
            var workingDays = attendance?.WorkingDays ?? daysInMonth;
            var paidDays = attendance?.PaidDays ?? (decimal)daysInMonth;
            var leaveDays = attendance?.LeaveDays ?? 0;
            var absent = attendance?.AbsentDays ?? 0;

            // Gross prorated
            var grossProrated = workingDays > 0
                ? Math.Round(assignment.GrossMonthlySalary * paidDays / workingDays, 2)
                : 0m;

            // Standard breakdown: 40% Basic, 40% HRA, 20% Special Allowance
            var basic = Math.Round(grossProrated * 0.40m, 2);
            var hra = Math.Round(grossProrated * 0.40m, 2);
            var special = grossProrated - basic - hra;

            // LOP days = absent days
            var lopDays = absent;
            var dailyRate = workingDays > 0 ? assignment.GrossMonthlySalary / workingDays : 0m;
            var lopDeduction = Math.Round(dailyRate * lopDays, 2);

            // PF: 12% of Basic capped at ₹1,800
            var pfWage = basic;
            var empPf = Math.Min(Math.Round(pfWage * 0.12m, 2), 1800m);
            var empPfEmployer = empPf; // Employer match

            // ESI: only if gross ≤ ₹21,000
            var (empEsi, employerEsi) = grossProrated <= 21000m
                ? (Math.Round(grossProrated * 0.0075m, 2), Math.Round(grossProrated * 0.0325m, 2))
                : (0m, 0m);

            // PT (Karnataka slab example): ₹200/month for income > 15,000
            var profTax = grossProrated > 15000m ? 200m : 0m;

            var totalDeductions = empPf + empEsi + profTax + lopDeduction;
            var netPay = grossProrated - totalDeductions;

            var payslip = new EmployeePayslip
            {
                TenantId = _tenant.TenantId,
                PayrollRunId = run.Id,
                EmployeeId = assignment.EmployeeId,
                EmployeeCode = assignment.Employee!.EmployeeCode,
                EmployeeName = assignment.Employee.FullName,
                Department = assignment.Employee.Department,
                Designation = assignment.Employee.Designation,
                Year = request.Year,
                Month = request.Month,
                WorkingDays = workingDays,
                PaidDays = paidDays,
                AbsentDays = absent,
                LeaveDays = leaveDays,
                LopDays = lopDays,
                GrossMonthlySalary = assignment.GrossMonthlySalary,
                BasicPay = basic,
                Hra = hra,
                SpecialAllowance = special,
                GrossEarnings = grossProrated,
                EmployeePf = empPf,
                EmployerPf = empPfEmployer,
                EmployeeEsi = empEsi,
                EmployerEsi = employerEsi,
                ProfessionalTax = profTax,
                LopDeduction = lopDeduction,
                TotalDeductions = totalDeductions,
                NetPayable = netPay,
                BankAccountNumber = assignment.Employee.BankAccountNumber,
                BankIfscCode = assignment.Employee.BankIfscCode,
                PayslipStatus = PayslipStatus.Generated,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = _tenant.CurrentUserId ?? "system"
            };
            payslips.Add(payslip);
        }

        run.Payslips = payslips;
        run.EmployeeCount = payslips.Count;
        run.TotalGrossEarnings = payslips.Sum(p => p.GrossEarnings);
        run.TotalDeductions = payslips.Sum(p => p.TotalDeductions);
        run.TotalNetPayable = payslips.Sum(p => p.NetPayable);
        run.TotalEmployerPfContribution = payslips.Sum(p => p.EmployerPf);
        run.TotalEmployerEsiContribution = payslips.Sum(p => p.EmployerEsi);
        run.TotalTdsDeducted = payslips.Sum(p => p.TdsDeducted);

        _db.PayrollRuns.Add(run);
        await _db.SaveChangesAsync();

        return ApiResponse<PayrollRunSummaryDto>.Ok(ToRunDto(run));
    }

    public async Task<ApiResponse<PayrollRunSummaryDto>> GetPayrollRunAsync(Guid id)
    {
        var run = await _db.PayrollRuns.FindAsync(id);
        if (run is null) return ApiResponse<PayrollRunSummaryDto>.Fail("Payroll run not found.");
        return ApiResponse<PayrollRunSummaryDto>.Ok(ToRunDto(run));
    }

    public async Task<ApiResponse<IEnumerable<PayrollRunSummaryDto>>> ListPayrollRunsAsync(int? year = null)
    {
        var q = _db.PayrollRuns.AsQueryable();
        if (year.HasValue) q = q.Where(r => r.Year == year.Value);
        var runs = await q.OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync();
        return ApiResponse<IEnumerable<PayrollRunSummaryDto>>.Ok(runs.Select(ToRunDto));
    }

    public async Task<ApiResponse<IEnumerable<PayslipDto>>> GetPayslipsForRunAsync(Guid runId)
    {
        var payslips = await _db.EmployeePayslips
            .Where(p => p.PayrollRunId == runId)
            .OrderBy(p => p.EmployeeCode)
            .ToListAsync();
        return ApiResponse<IEnumerable<PayslipDto>>.Ok(payslips.Select(ToPayslipDto));
    }

    public async Task<ApiResponse<PayslipDto>> GetPayslipAsync(Guid payslipId)
    {
        var payslip = await _db.EmployeePayslips.FindAsync(payslipId);
        if (payslip is null) return ApiResponse<PayslipDto>.Fail("Payslip not found.");
        return ApiResponse<PayslipDto>.Ok(ToPayslipDto(payslip));
    }

    public async Task<ApiResponse<bool>> ApprovePayrollRunAsync(Guid runId)
    {
        var run = await _db.PayrollRuns.FindAsync(runId);
        if (run is null) return ApiResponse<bool>.Fail("Payroll run not found.");
        run.Approve(_tenant.CurrentUserId ?? "system");
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> MarkPayrollPaidAsync(Guid runId)
    {
        var run = await _db.PayrollRuns.FindAsync(runId);
        if (run is null) return ApiResponse<bool>.Fail("Payroll run not found.");
        run.MarkPaid();
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> ReversePayrollRunAsync(Guid runId, string reason)
    {
        var run = await _db.PayrollRuns.FindAsync(runId);
        if (run is null) return ApiResponse<bool>.Fail("Payroll run not found.");
        run.Reverse(reason);
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    private static PayrollRunSummaryDto ToRunDto(PayrollRun r) => new(
        r.Id, r.RunNumber, r.MonthName, r.Status, r.EmployeeCount,
        r.TotalGrossEarnings, r.TotalDeductions, r.TotalNetPayable,
        r.TotalTdsDeducted, r.TotalEmployerPfContribution, r.CreatedAt);

    private static PayslipDto ToPayslipDto(EmployeePayslip p) => new(
        p.Id, p.EmployeeCode, p.EmployeeName, p.Department,
        p.WorkingDays, p.PaidDays, p.AbsentDays, p.LopDays,
        p.GrossMonthlySalary, p.BasicPay, p.Hra, p.SpecialAllowance,
        p.OtherEarnings, p.GrossEarnings, p.EmployeePf, p.EmployeeEsi,
        p.ProfessionalTax, p.TdsDeducted, p.LopDeduction,
        p.TotalDeductions, p.NetPayable, p.PayslipStatus);
}
