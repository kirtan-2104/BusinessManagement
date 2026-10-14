using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.Platform.Tenancy.Entities;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Subscriptions.Services;

public interface ITenantLifecycleService
{
    Task<Result<PlatformOverviewDto>> GetPlatformOverviewAsync(CancellationToken cancellationToken = default);
    Task<Result<List<PlatformTenantSummaryDto>>> GetAllTenantsSummaryAsync(string? search = null, SubscriptionStatus? status = null, CancellationToken cancellationToken = default);
    Task<Result<bool>> SuspendTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Result<bool>> ReactivateTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Result<PlatformTenantSummaryDto>> ProvisionTenantAsync(ProvisionTenantRequest request, CancellationToken cancellationToken = default);
}

public class TenantLifecycleService : ITenantLifecycleService
{
    private readonly TenancyDbContext _tenancyDbContext;
    private readonly SubscriptionDbContext _subDbContext;

    public TenantLifecycleService(
        TenancyDbContext tenancyDbContext,
        SubscriptionDbContext subDbContext)
    {
        _tenancyDbContext = tenancyDbContext;
        _subDbContext = subDbContext;
    }

    public async Task<Result<PlatformOverviewDto>> GetPlatformOverviewAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .Where(t => !t.IsDeleted)
            .ToListAsync(cancellationToken);

        var subs = await _subDbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .Where(s => !s.IsDeleted)
            .ToListAsync(cancellationToken);

        var totalTenants = tenants.Count;
        var activeTenants = tenants.Count(t => t.IsActive);
        var trialTenants = subs.Count(s => s.Status == SubscriptionStatus.Trial);
        var suspendedTenants = tenants.Count(t => !t.IsActive);

        // MRR Calculation
        decimal mrr = 0;
        var planDistribution = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var sub in subs.Where(s => s.Status == SubscriptionStatus.Active))
        {
            var planCode = sub.Plan?.Code ?? "CUSTOM";
            planDistribution[planCode] = planDistribution.GetValueOrDefault(planCode) + 1;

            if (sub.Plan != null)
            {
                if (sub.BillingCycle == BillingCycle.Monthly)
                {
                    mrr += sub.Plan.MonthlyPrice;
                }
                else
                {
                    mrr += sub.Plan.AnnualPrice / 12m;
                }
            }
        }

        var dto = new PlatformOverviewDto(
            TotalTenants: totalTenants,
            ActiveTenants: activeTenants,
            TrialTenants: trialTenants,
            SuspendedTenants: suspendedTenants,
            MonthlyRecurringRevenue: Math.Round(mrr, 2),
            AnnualRecurringRevenue: Math.Round(mrr * 12m, 2),
            PlanDistribution: planDistribution);

        return Result<PlatformOverviewDto>.Success(dto);
    }

    public async Task<Result<List<PlatformTenantSummaryDto>>> GetAllTenantsSummaryAsync(
        string? search = null,
        SubscriptionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .Where(t => !t.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(s) || t.Code.ToLower().Contains(s));
        }

        var tenants = await query
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        var tenantIds = tenants.Select(t => t.Id).ToList();

        var subs = await _subDbContext.Subscriptions
            .IgnoreQueryFilters()
            .Include(s => s.Plan)
            .Where(s => tenantIds.Contains(s.TenantId) && !s.IsDeleted)
            .ToDictionaryAsync(s => s.TenantId, cancellationToken);

        var results = new List<PlatformTenantSummaryDto>();
        foreach (var t in tenants)
        {
            subs.TryGetValue(t.Id, out var sub);

            if (status.HasValue && sub?.Status != status.Value)
            {
                continue;
            }

            results.Add(new PlatformTenantSummaryDto(
                t.Id,
                t.Code,
                t.Name,
                t.BusinessType,
                t.BaseCurrencyCode,
                t.IsActive,
                t.CreatedAt,
                sub?.Plan?.Code,
                sub?.Plan?.Name,
                sub?.Status,
                sub?.CurrentPeriodEnd));
        }

        return Result<List<PlatformTenantSummaryDto>>.Success(results);
    }

    public async Task<Result<bool>> SuspendTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

        if (tenant == null)
        {
            return Result<bool>.Failure(Error.NotFound("Tenant", tenantId));
        }

        tenant.Deactivate();

        var sub = await _subDbContext.Subscriptions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && !s.IsDeleted, cancellationToken);

        sub?.Suspend();

        await _tenancyDbContext.SaveChangesAsync(cancellationToken);
        await _subDbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> ReactivateTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == tenantId && !t.IsDeleted, cancellationToken);

        if (tenant == null)
        {
            return Result<bool>.Failure(Error.NotFound("Tenant", tenantId));
        }

        tenant.Activate();

        var sub = await _subDbContext.Subscriptions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && !s.IsDeleted, cancellationToken);

        sub?.Reactivate();

        await _tenancyDbContext.SaveChangesAsync(cancellationToken);
        await _subDbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    public async Task<Result<PlatformTenantSummaryDto>> ProvisionTenantAsync(ProvisionTenantRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _tenancyDbContext.Tenants
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Code == code && !t.IsDeleted, cancellationToken);

        if (exists)
        {
            return Result<PlatformTenantSummaryDto>.Failure(Error.Conflict("DUPLICATE_TENANT_CODE", $"Tenant with code '{code}' already exists."));
        }

        var plan = await _subDbContext.Plans.FindAsync(new object[] { request.PlanId }, cancellationToken);
        if (plan == null)
        {
            return Result<PlatformTenantSummaryDto>.Failure(Error.NotFound("SubscriptionPlan", request.PlanId));
        }

        var tenantId = Guid.NewGuid();
        var tenant = new Tenant(
            id: tenantId,
            code: code,
            name: request.Name,
            businessType: request.BusinessType,
            baseCurrencyCode: request.Currency,
            fiscalYearStartMonth: 4);

        tenant.SetActiveModules(plan.AllowedModulesJson);
        _tenancyDbContext.Tenants.Add(tenant);
        await _tenancyDbContext.SaveChangesAsync(cancellationToken);

        // Create initial subscription
        var now = DateTime.UtcNow;
        var periodEnd = request.BillingCycle == BillingCycle.Annual ? now.AddYears(1) : now.AddDays(30);

        var sub = new TenantSubscription(
            id: Guid.NewGuid(),
            tenantId: tenantId,
            planId: plan.Id,
            status: SubscriptionStatus.Active,
            billingCycle: request.BillingCycle,
            periodStart: now,
            periodEnd: periodEnd);

        _subDbContext.Subscriptions.Add(sub);

        // Initial paid invoice for provisioned tenant
        var price = request.BillingCycle == BillingCycle.Annual ? plan.AnnualPrice : plan.MonthlyPrice;
        var invoice = new SubscriptionInvoice(
            Guid.NewGuid(),
            tenantId,
            sub.Id,
            $"INV-PROV-{DateTime.UtcNow:yyyyMM}-{Random.Shared.Next(1000, 9999)}",
            price,
            request.Currency,
            now,
            periodEnd,
            "SIMULATED");
        invoice.MarkPaid($"PAY-INIT-{Guid.NewGuid().ToString("N")[..12]}", now);
        _subDbContext.Invoices.Add(invoice);

        await _subDbContext.SaveChangesAsync(cancellationToken);

        var summary = new PlatformTenantSummaryDto(
            tenant.Id,
            tenant.Code,
            tenant.Name,
            tenant.BusinessType,
            tenant.BaseCurrencyCode,
            tenant.IsActive,
            tenant.CreatedAt,
            plan.Code,
            plan.Name,
            sub.Status,
            sub.CurrentPeriodEnd);

        return Result<PlatformTenantSummaryDto>.Success(summary);
    }
}
