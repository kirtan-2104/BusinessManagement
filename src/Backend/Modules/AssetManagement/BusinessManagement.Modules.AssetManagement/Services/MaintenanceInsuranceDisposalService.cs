using BusinessManagement.Modules.AssetManagement.DTOs;
using BusinessManagement.Modules.AssetManagement.Entities;
using BusinessManagement.Modules.AssetManagement.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.AssetManagement.Services;

// ─── Maintenance Service ──────────────────────────────────────────────────────

public interface IMaintenanceService
{
    Task<ApiResponse<Guid>> ScheduleMaintenanceAsync(ScheduleMaintenanceRequest request);
    Task<ApiResponse<bool>> CompleteMaintenanceAsync(Guid scheduleId, CompleteMaintenanceRequest request);
    Task<ApiResponse<IEnumerable<MaintenanceDto>>> GetMaintenanceSchedulesAsync(Guid assetId);
    Task<ApiResponse<IEnumerable<MaintenanceDto>>> GetOverdueMaintenanceAsync();
}

public class MaintenanceService : IMaintenanceService
{
    private readonly AssetManagementDbContext _db;
    private readonly ITenantContext _tenant;

    public MaintenanceService(AssetManagementDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<Guid>> ScheduleMaintenanceAsync(ScheduleMaintenanceRequest request)
    {
        var asset = await _db.FixedAssets.FindAsync(request.FixedAssetId);
        if (asset is null) return ApiResponse<Guid>.Fail("Asset not found.");

        var schedule = new AssetMaintenanceSchedule
        {
            TenantId = _tenant.TenantId,
            FixedAssetId = request.FixedAssetId,
            MaintenanceNumber = request.MaintenanceNumber,
            Type = request.Type,
            Status = MaintenanceStatus.Scheduled,
            ScheduledDate = request.ScheduledDate,
            VendorName = request.VendorName,
            EstimatedCost = request.EstimatedCost,
            WorkOrderNumber = request.WorkOrderNumber,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };

        _db.MaintenanceSchedules.Add(schedule);
        await _db.SaveChangesAsync();
        return ApiResponse<Guid>.Ok(schedule.Id);
    }

    public async Task<ApiResponse<bool>> CompleteMaintenanceAsync(Guid scheduleId, CompleteMaintenanceRequest request)
    {
        var schedule = await _db.MaintenanceSchedules.FindAsync(scheduleId);
        if (schedule is null) return ApiResponse<bool>.Fail("Maintenance schedule not found.");
        schedule.Complete(request.ActualCost, request.CompletionNotes, request.NextMaintenanceDue);
        schedule.UpdatedAt = DateTime.UtcNow;
        schedule.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<IEnumerable<MaintenanceDto>>> GetMaintenanceSchedulesAsync(Guid assetId)
    {
        var schedules = await _db.MaintenanceSchedules
            .Where(m => m.FixedAssetId == assetId)
            .OrderByDescending(m => m.ScheduledDate)
            .ToListAsync();
        return ApiResponse<IEnumerable<MaintenanceDto>>.Ok(schedules.Select(ToDto));
    }

    public async Task<ApiResponse<IEnumerable<MaintenanceDto>>> GetOverdueMaintenanceAsync()
    {
        var overdue = await _db.MaintenanceSchedules
            .Where(m => m.Status == MaintenanceStatus.Scheduled &&
                        m.ScheduledDate < DateTime.Today)
            .OrderBy(m => m.ScheduledDate)
            .ToListAsync();
        return ApiResponse<IEnumerable<MaintenanceDto>>.Ok(overdue.Select(ToDto));
    }

    private static MaintenanceDto ToDto(AssetMaintenanceSchedule m) => new(
        m.Id, m.MaintenanceNumber, m.FixedAssetId, m.Type, m.Status,
        m.ScheduledDate, m.CompletedDate, m.EstimatedCost, m.ActualCost,
        m.VendorName, m.NextMaintenanceDue);
}

// ─── Insurance Service ────────────────────────────────────────────────────────

public interface IInsuranceService
{
    Task<ApiResponse<Guid>> AddPolicyAsync(AddInsurancePolicyRequest request);
    Task<ApiResponse<IEnumerable<InsurancePolicyDto>>> GetPoliciesAsync(Guid assetId);
    Task<ApiResponse<IEnumerable<InsurancePolicyDto>>> GetExpiringPoliciesAsync(int withinDays = 30);
}

public class InsuranceService : IInsuranceService
{
    private readonly AssetManagementDbContext _db;
    private readonly ITenantContext _tenant;

    public InsuranceService(AssetManagementDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<Guid>> AddPolicyAsync(AddInsurancePolicyRequest request)
    {
        var policy = new AssetInsurancePolicy
        {
            TenantId = _tenant.TenantId,
            FixedAssetId = request.FixedAssetId,
            PolicyNumber = request.PolicyNumber,
            InsurerName = request.InsurerName,
            PolicyType = request.PolicyType,
            SumInsured = request.SumInsured,
            AnnualPremium = request.AnnualPremium,
            PolicyStartDate = request.PolicyStartDate,
            PolicyEndDate = request.PolicyEndDate,
            Status = InsurancePolicyStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };
        _db.InsurancePolicies.Add(policy);
        await _db.SaveChangesAsync();
        return ApiResponse<Guid>.Ok(policy.Id);
    }

    public async Task<ApiResponse<IEnumerable<InsurancePolicyDto>>> GetPoliciesAsync(Guid assetId)
    {
        var policies = await _db.InsurancePolicies
            .Where(p => p.FixedAssetId == assetId)
            .OrderByDescending(p => p.PolicyStartDate)
            .ToListAsync();
        return ApiResponse<IEnumerable<InsurancePolicyDto>>.Ok(policies.Select(ToDto));
    }

    public async Task<ApiResponse<IEnumerable<InsurancePolicyDto>>> GetExpiringPoliciesAsync(int withinDays = 30)
    {
        var cutoff = DateTime.Today.AddDays(withinDays);
        var policies = await _db.InsurancePolicies
            .Where(p => p.Status == InsurancePolicyStatus.Active &&
                        p.PolicyEndDate <= cutoff)
            .OrderBy(p => p.PolicyEndDate)
            .ToListAsync();
        return ApiResponse<IEnumerable<InsurancePolicyDto>>.Ok(policies.Select(ToDto));
    }

    private static InsurancePolicyDto ToDto(AssetInsurancePolicy p) => new(
        p.Id, p.PolicyNumber, p.InsurerName, p.PolicyType, p.SumInsured,
        p.AnnualPremium, p.PolicyStartDate, p.PolicyEndDate, p.Status, p.DaysToExpiry);
}

// ─── Disposal Service ─────────────────────────────────────────────────────────

public interface IDisposalService
{
    Task<ApiResponse<DisposalDto>> InitiateDisposalAsync(InitiateDisposalRequest request);
    Task<ApiResponse<bool>> ApproveDisposalAsync(Guid disposalId);
    Task<ApiResponse<bool>> CompleteDisposalAsync(Guid disposalId);
    Task<ApiResponse<IEnumerable<DisposalDto>>> ListDisposalsAsync(DisposalStatus? status = null);
}

public class DisposalService : IDisposalService
{
    private readonly AssetManagementDbContext _db;
    private readonly ITenantContext _tenant;

    public DisposalService(AssetManagementDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<DisposalDto>> InitiateDisposalAsync(InitiateDisposalRequest request)
    {
        var asset = await _db.FixedAssets.FindAsync(request.FixedAssetId);
        if (asset is null) return ApiResponse<DisposalDto>.Fail("Asset not found.");
        if (asset.Status == AssetStatus.Disposed)
            return ApiResponse<DisposalDto>.Fail("Asset is already disposed.");

        var disposal = new AssetDisposal
        {
            TenantId = _tenant.TenantId,
            FixedAssetId = request.FixedAssetId,
            DisposalNumber = request.DisposalNumber,
            DisposalType = request.DisposalType,
            DisposalDate = request.DisposalDate,
            NetBookValueAtDisposal = asset.NetBookValue,
            SaleProceeds = request.SaleProceeds,
            ScrapValue = request.ScrapValue,
            BuyerName = request.BuyerName,
            BuyerContact = request.BuyerContact,
            Remarks = request.Remarks,
            Status = DisposalStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };
        _db.AssetDisposals.Add(disposal);
        await _db.SaveChangesAsync();
        return ApiResponse<DisposalDto>.Ok(ToDto(disposal, asset));
    }

    public async Task<ApiResponse<bool>> ApproveDisposalAsync(Guid disposalId)
    {
        var disposal = await _db.AssetDisposals.FindAsync(disposalId);
        if (disposal is null) return ApiResponse<bool>.Fail("Disposal not found.");
        disposal.Approve(_tenant.CurrentUserId ?? "system");
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> CompleteDisposalAsync(Guid disposalId)
    {
        var disposal = await _db.AssetDisposals.Include(d => d.FixedAsset).FirstOrDefaultAsync(d => d.Id == disposalId);
        if (disposal is null) return ApiResponse<bool>.Fail("Disposal not found.");
        disposal.Complete();

        // Mark asset as Disposed
        if (disposal.FixedAsset is not null)
            disposal.FixedAsset.Status = AssetStatus.Disposed;

        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<IEnumerable<DisposalDto>>> ListDisposalsAsync(DisposalStatus? status = null)
    {
        var q = _db.AssetDisposals.Include(d => d.FixedAsset).AsQueryable();
        if (status.HasValue) q = q.Where(d => d.Status == status.Value);
        var disposals = await q.OrderByDescending(d => d.DisposalDate).ToListAsync();
        return ApiResponse<IEnumerable<DisposalDto>>.Ok(
            disposals.Select(d => ToDto(d, d.FixedAsset!)));
    }

    private static DisposalDto ToDto(AssetDisposal d, FixedAsset a) => new(
        d.Id, d.DisposalNumber, d.FixedAssetId, a.AssetCode, d.DisposalType,
        d.Status, d.DisposalDate, d.NetBookValueAtDisposal,
        d.SaleProceeds, d.GainOrLossOnDisposal, d.BuyerName);
}
