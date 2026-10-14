using System.Text.Json;
using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Subscriptions.Services;

public interface IFeatureEntitlementService
{
    Task<Result<EntitlementStatusDto>> GetEntitlementsAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
    Task<Result<bool>> CheckCanAddUserAsync(Guid tenantId, int currentCount, CancellationToken cancellationToken = default);
    Task<Result<bool>> CheckCanAddBranchAsync(Guid tenantId, int currentCount, CancellationToken cancellationToken = default);
    Task<Result<bool>> CheckCanAddWarehouseAsync(Guid tenantId, int currentCount, CancellationToken cancellationToken = default);
    Task<Result<bool>> CheckModuleAccessAsync(Guid tenantId, string moduleCode, CancellationToken cancellationToken = default);
}

public class FeatureEntitlementService : IFeatureEntitlementService
{
    private readonly SubscriptionDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public FeatureEntitlementService(SubscriptionDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<EntitlementStatusDto>> GetEntitlementsAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        var targetTenantId = tenantId ?? _tenantContext.TenantId;

        var sub = await _dbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == targetTenantId && !s.IsDeleted, cancellationToken);

        if (sub == null || sub.Plan == null)
        {
            // Fallback for tenants without explicit subscription record
            var defaultDto = new EntitlementStatusDto(
                targetTenantId,
                "STARTER",
                "Starter Tier (Default)",
                true,
                1,
                5,
                false,
                1,
                2,
                false,
                1,
                2,
                false,
                new List<string> { "Trading", "Finance", "Tax", "Reporting" });
            return Result<EntitlementStatusDto>.Success(defaultDto);
        }

        var allowedModules = ParseModules(sub.Plan.AllowedModulesJson);

        var isSubActive = sub.Status == SubscriptionStatus.Active ||
                         (sub.Status == SubscriptionStatus.Trial && sub.TrialEndsAt > DateTime.UtcNow);

        var dto = new EntitlementStatusDto(
            targetTenantId,
            sub.Plan.Code,
            sub.Plan.Name,
            isSubActive,
            0,
            sub.Plan.MaxUsers,
            false,
            0,
            sub.Plan.MaxBranches,
            false,
            0,
            sub.Plan.MaxWarehouses,
            false,
            allowedModules);

        return Result<EntitlementStatusDto>.Success(dto);
    }

    public async Task<Result<bool>> CheckCanAddUserAsync(Guid tenantId, int currentCount, CancellationToken cancellationToken = default)
    {
        var sub = await _dbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && !s.IsDeleted, cancellationToken);

        var maxUsers = sub?.Plan?.MaxUsers ?? 5; // Starter default

        if (currentCount >= maxUsers)
        {
            return Result<bool>.Failure(Error.BusinessRule("PLAN_USER_LIMIT_EXCEEDED", $"Maximum user limit of {maxUsers} reached for this subscription plan."));
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> CheckCanAddBranchAsync(Guid tenantId, int currentCount, CancellationToken cancellationToken = default)
    {
        var sub = await _dbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && !s.IsDeleted, cancellationToken);

        var maxBranches = sub?.Plan?.MaxBranches ?? 2;

        if (currentCount >= maxBranches)
        {
            return Result<bool>.Failure(Error.BusinessRule("PLAN_BRANCH_LIMIT_EXCEEDED", $"Maximum branch limit of {maxBranches} reached for this subscription plan."));
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> CheckCanAddWarehouseAsync(Guid tenantId, int currentCount, CancellationToken cancellationToken = default)
    {
        var sub = await _dbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && !s.IsDeleted, cancellationToken);

        var maxWarehouses = sub?.Plan?.MaxWarehouses ?? 2;

        if (currentCount >= maxWarehouses)
        {
            return Result<bool>.Failure(Error.BusinessRule("PLAN_WAREHOUSE_LIMIT_EXCEEDED", $"Maximum warehouse limit of {maxWarehouses} reached for this subscription plan."));
        }

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> CheckModuleAccessAsync(Guid tenantId, string moduleCode, CancellationToken cancellationToken = default)
    {
        var sub = await _dbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && !s.IsDeleted, cancellationToken);

        if (sub == null || sub.Plan == null)
        {
            return Result<bool>.Success(true); // default permissive for base modules
        }

        var allowed = ParseModules(sub.Plan.AllowedModulesJson);
        if (!allowed.Any(m => string.Equals(m, moduleCode, StringComparison.OrdinalIgnoreCase)))
        {
            return Result<bool>.Failure(Error.BusinessRule("MODULE_NOT_ENTITLED", $"Module '{moduleCode}' is not included in the '{sub.Plan.Name}' plan."));
        }

        return Result<bool>.Success(true);
    }

    private static List<string> ParseModules(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<string>();
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }
}
