using BusinessManagement.Modules.Payroll.DTOs;
using BusinessManagement.Modules.Payroll.Entities;
using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payroll.Services;

public interface IStatutoryComplianceService
{
    Task<ApiResponse<Guid>> CreateTdsProjectionAsync(TdsProjectionRequest request);
    Task<ApiResponse<TdsProjection>> GetTdsProjectionAsync(Guid employeeId, int fy);
    Task<ApiResponse<Guid>> CreateStatutoryReturnAsync(StatutoryReturnRequest request);
    Task<ApiResponse<bool>> FileStatutoryReturnAsync(Guid returnId, FileStatutoryReturnRequest request);
    Task<ApiResponse<IEnumerable<StatutoryReturn>>> GetPendingStatutoryReturnsAsync();
}

public class StatutoryComplianceService : IStatutoryComplianceService
{
    private readonly PayrollDbContext _db;
    private readonly ITenantContext _tenant;

    public StatutoryComplianceService(PayrollDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<Guid>> CreateTdsProjectionAsync(TdsProjectionRequest request)
    {
        var existing = await _db.TdsProjections.FirstOrDefaultAsync(t =>
            t.TenantId == _tenant.TenantId &&
            t.EmployeeId == request.EmployeeId &&
            t.FinancialYear == request.FinancialYear);

        decimal taxLiability = request.Regime == TdsRegime.NewRegime
            ? TdsProjection.ComputeNewRegimeTax(
                request.ProjectedGrossIncome - request.Section80C - 75000m - request.HraExemption)
            : TdsProjection.ComputeOldRegimeTax(
                request.ProjectedGrossIncome - request.Section80C - request.Section80D
                - request.HraExemption - request.OtherDeductions - 50000m);

        if (existing is not null)
        {
            existing.Regime = request.Regime;
            existing.ProjectedGrossIncome = request.ProjectedGrossIncome;
            existing.Section80C = request.Section80C;
            existing.Section80D = request.Section80D;
            existing.HraExemption = request.HraExemption;
            existing.OtherDeductions = request.OtherDeductions;
            existing.TotalTaxLiability = taxLiability;
            existing.LastUpdated = DateTime.UtcNow;
            existing.UpdatedBy = _tenant.CurrentUserId ?? "system";
            await _db.SaveChangesAsync();
            return ApiResponse<Guid>.Ok(existing.Id);
        }

        var projection = new TdsProjection
        {
            TenantId = _tenant.TenantId,
            EmployeeId = request.EmployeeId,
            FinancialYear = request.FinancialYear,
            Regime = request.Regime,
            ProjectedGrossIncome = request.ProjectedGrossIncome,
            Section80C = request.Section80C,
            Section80D = request.Section80D,
            HraExemption = request.HraExemption,
            OtherDeductions = request.OtherDeductions,
            TotalTaxLiability = taxLiability,
            LastUpdated = DateTime.UtcNow,
            UpdatedBy = _tenant.CurrentUserId ?? "system"
        };
        _db.TdsProjections.Add(projection);
        await _db.SaveChangesAsync();
        return ApiResponse<Guid>.Ok(projection.Id);
    }

    public async Task<ApiResponse<TdsProjection>> GetTdsProjectionAsync(Guid employeeId, int fy)
    {
        var projection = await _db.TdsProjections.FirstOrDefaultAsync(t =>
            t.EmployeeId == employeeId && t.FinancialYear == fy);
        if (projection is null)
            return ApiResponse<TdsProjection>.Fail("TDS projection not found.");
        return ApiResponse<TdsProjection>.Ok(projection);
    }

    public async Task<ApiResponse<Guid>> CreateStatutoryReturnAsync(StatutoryReturnRequest request)
    {
        var ret = new StatutoryReturn
        {
            TenantId = _tenant.TenantId,
            ReturnType = request.ReturnType,
            Year = request.Year,
            Month = request.Month,
            Amount = request.Amount,
            DueDate = request.DueDate,
            Status = StatutoryReturnStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };
        _db.StatutoryReturns.Add(ret);
        await _db.SaveChangesAsync();
        return ApiResponse<Guid>.Ok(ret.Id);
    }

    public async Task<ApiResponse<bool>> FileStatutoryReturnAsync(Guid returnId, FileStatutoryReturnRequest request)
    {
        var ret = await _db.StatutoryReturns.FindAsync(returnId);
        if (ret is null) return ApiResponse<bool>.Fail("Statutory return not found.");
        ret.MarkFiled(request.ChallanNumber, request.ReferenceNumber);
        ret.UpdatedAt = DateTime.UtcNow;
        ret.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<IEnumerable<StatutoryReturn>>> GetPendingStatutoryReturnsAsync()
    {
        var pending = await _db.StatutoryReturns
            .Where(r => r.Status == StatutoryReturnStatus.Pending)
            .OrderBy(r => r.DueDate)
            .ToListAsync();
        return ApiResponse<IEnumerable<StatutoryReturn>>.Ok(pending);
    }
}
