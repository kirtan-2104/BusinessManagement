using System.Text.Json;
using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Subscriptions.Services;

public interface ISubscriptionService
{
    Task<Result<List<SubscriptionPlanDto>>> GetPlansAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<SubscriptionPlanDto>> GetPlanByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<SubscriptionPlanDto>> CreatePlanAsync(CreateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
    Task<Result<SubscriptionPlanDto>> UpdatePlanAsync(Guid id, UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);

    Task<Result<TenantSubscriptionDto>> GetCurrentSubscriptionAsync(CancellationToken cancellationToken = default);
    Task<Result<TenantSubscriptionDto>> ChangeSubscriptionAsync(ChangeSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<Result<TenantSubscriptionDto>> CancelSubscriptionAsync(CancellationToken cancellationToken = default);

    Task<Result<List<SubscriptionInvoiceDto>>> GetInvoicesAsync(CancellationToken cancellationToken = default);
    Task<Result<SubscriptionInvoiceDto>> PayInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
}

public class SubscriptionService : ISubscriptionService
{
    private readonly SubscriptionDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly IBillingGateway _billingGateway;

    public SubscriptionService(
        SubscriptionDbContext dbContext,
        ITenantContext tenantContext,
        IBillingGateway billingGateway)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _billingGateway = billingGateway;
    }

    public async Task<Result<List<SubscriptionPlanDto>>> GetPlansAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Plans.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive && p.IsPublic);
        }

        var plans = await query
            .OrderBy(p => p.MonthlyPrice)
            .ToListAsync(cancellationToken);

        var dtos = plans.Select(MapPlanToDto).ToList();
        return Result<List<SubscriptionPlanDto>>.Success(dtos);
    }

    public async Task<Result<SubscriptionPlanDto>> GetPlanByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var plan = await _dbContext.Plans.FindAsync(new object[] { id }, cancellationToken);
        if (plan == null)
        {
            return Result<SubscriptionPlanDto>.Failure(Error.NotFound("SubscriptionPlan", id));
        }

        return Result<SubscriptionPlanDto>.Success(MapPlanToDto(plan));
    }

    public async Task<Result<SubscriptionPlanDto>> CreatePlanAsync(CreateSubscriptionPlanRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _dbContext.Plans.AnyAsync(p => p.Code == code, cancellationToken);
        if (exists)
        {
            return Result<SubscriptionPlanDto>.Failure(Error.Conflict("DUPLICATE_PLAN_CODE", $"A plan with code '{code}' already exists."));
        }

        var plan = new SubscriptionPlan(
            id: Guid.NewGuid(),
            code: code,
            name: request.Name,
            tier: request.Tier,
            description: request.Description,
            monthlyPrice: request.MonthlyPrice,
            annualPrice: request.AnnualPrice,
            maxUsers: request.MaxUsers,
            maxBranches: request.MaxBranches,
            maxWarehouses: request.MaxWarehouses,
            maxMonthlyTransactions: request.MaxMonthlyTransactions,
            storageGb: request.StorageGb,
            allowedModulesJson: JsonSerializer.Serialize(request.AllowedModules),
            currency: request.Currency,
            isPublic: request.IsPublic);

        _dbContext.Plans.Add(plan);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<SubscriptionPlanDto>.Success(MapPlanToDto(plan));
    }

    public async Task<Result<SubscriptionPlanDto>> UpdatePlanAsync(Guid id, UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken = default)
    {
        var plan = await _dbContext.Plans.FindAsync(new object[] { id }, cancellationToken);
        if (plan == null)
        {
            return Result<SubscriptionPlanDto>.Failure(Error.NotFound("SubscriptionPlan", id));
        }

        plan.UpdatePricing(request.MonthlyPrice, request.AnnualPrice);
        plan.UpdateQuotas(request.MaxUsers, request.MaxBranches, request.MaxWarehouses, request.MaxMonthlyTransactions, request.StorageGb);
        plan.SetAllowedModules(JsonSerializer.Serialize(request.AllowedModules));
        plan.SetActive(request.IsActive);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<SubscriptionPlanDto>.Success(MapPlanToDto(plan));
    }

    public async Task<Result<TenantSubscriptionDto>> GetCurrentSubscriptionAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var sub = await _dbContext.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (sub == null)
        {
            // Auto-enroll tenant in default starter plan if missing
            var starterPlan = await _dbContext.Plans.FirstOrDefaultAsync(p => p.Code == "STARTER" || p.Tier == PlanTier.Starter, cancellationToken);
            if (starterPlan == null)
            {
                starterPlan = new SubscriptionPlan(
                    Guid.NewGuid(), "STARTER", "Starter Plan", PlanTier.Starter, "Basic plan for small traders",
                    999m, 9990m, 5, 2, 2, 1000, 10,
                    JsonSerializer.Serialize(new[] { "Trading", "Finance", "Tax", "Reporting" }));
                _dbContext.Plans.Add(starterPlan);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            var now = DateTime.UtcNow;
            sub = new TenantSubscription(
                Guid.NewGuid(),
                tenantId,
                starterPlan.Id,
                SubscriptionStatus.Active,
                BillingCycle.Monthly,
                now,
                now.AddDays(30));

            _dbContext.Subscriptions.Add(sub);
            await _dbContext.SaveChangesAsync(cancellationToken);
            sub.GetType().GetProperty("Plan")?.SetValue(sub, starterPlan);
        }

        return Result<TenantSubscriptionDto>.Success(MapSubscriptionToDto(sub));
    }

    public async Task<Result<TenantSubscriptionDto>> ChangeSubscriptionAsync(ChangeSubscriptionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var newPlan = await _dbContext.Plans.FindAsync(new object[] { request.NewPlanId }, cancellationToken);
        if (newPlan == null)
        {
            return Result<TenantSubscriptionDto>.Failure(Error.NotFound("SubscriptionPlan", request.NewPlanId));
        }

        var sub = await _dbContext.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        var now = DateTime.UtcNow;
        var periodEnd = request.BillingCycle == BillingCycle.Annual ? now.AddYears(1) : now.AddDays(30);

        if (sub == null)
        {
            sub = new TenantSubscription(
                Guid.NewGuid(),
                tenantId,
                newPlan.Id,
                SubscriptionStatus.Active,
                request.BillingCycle,
                now,
                periodEnd);
            _dbContext.Subscriptions.Add(sub);
        }
        else
        {
            sub.ChangePlan(newPlan.Id, request.BillingCycle, periodEnd);
        }

        // Generate invoice for the new plan charge
        var price = request.BillingCycle == BillingCycle.Annual ? newPlan.AnnualPrice : newPlan.MonthlyPrice;
        var invNumber = $"INV-SUB-{DateTime.UtcNow:yyyyMM}-{Random.Shared.Next(1000, 9999)}";
        var invoice = new SubscriptionInvoice(
            Guid.NewGuid(),
            tenantId,
            sub.Id,
            invNumber,
            price,
            newPlan.Currency,
            now,
            periodEnd,
            "SIMULATED");

        // Automatically mark initial simulated payment success
        invoice.MarkPaid($"PAY-{Guid.NewGuid().ToString("N")[..12]}", DateTime.UtcNow);
        _dbContext.Invoices.Add(invoice);

        await _dbContext.SaveChangesAsync(cancellationToken);

        sub.GetType().GetProperty("Plan")?.SetValue(sub, newPlan);
        return Result<TenantSubscriptionDto>.Success(MapSubscriptionToDto(sub));
    }

    public async Task<Result<TenantSubscriptionDto>> CancelSubscriptionAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var sub = await _dbContext.Subscriptions
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (sub == null)
        {
            return Result<TenantSubscriptionDto>.Failure(Error.NotFound("TenantSubscription", tenantId));
        }

        sub.Cancel();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<TenantSubscriptionDto>.Success(MapSubscriptionToDto(sub));
    }

    public async Task<Result<List<SubscriptionInvoiceDto>>> GetInvoicesAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var invoices = await _dbContext.Invoices
            .Where(i => i.TenantId == tenantId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

        var dtos = invoices.Select(MapInvoiceToDto).ToList();
        return Result<List<SubscriptionInvoiceDto>>.Success(dtos);
    }

    public async Task<Result<SubscriptionInvoiceDto>> PayInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await _dbContext.Invoices.FindAsync(new object[] { invoiceId }, cancellationToken);
        if (invoice == null)
        {
            return Result<SubscriptionInvoiceDto>.Failure(Error.NotFound("SubscriptionInvoice", invoiceId));
        }

        if (invoice.Status == InvoiceStatus.Paid)
        {
            return Result<SubscriptionInvoiceDto>.Success(MapInvoiceToDto(invoice));
        }

        invoice.MarkPaid($"PAY-{Guid.NewGuid().ToString("N")[..12]}", DateTime.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<SubscriptionInvoiceDto>.Success(MapInvoiceToDto(invoice));
    }

    private static SubscriptionPlanDto MapPlanToDto(SubscriptionPlan p)
    {
        List<string> modules;
        try { modules = JsonSerializer.Deserialize<List<string>>(p.AllowedModulesJson) ?? new(); }
        catch { modules = new(); }

        return new SubscriptionPlanDto(
            p.Id,
            p.Code,
            p.Name,
            p.Tier,
            p.Description,
            p.MonthlyPrice,
            p.AnnualPrice,
            p.Currency,
            p.MaxUsers,
            p.MaxBranches,
            p.MaxWarehouses,
            p.MaxMonthlyTransactions,
            p.StorageGb,
            modules,
            p.IsActive,
            p.IsPublic);
    }

    private static TenantSubscriptionDto MapSubscriptionToDto(TenantSubscription s)
    {
        var now = DateTime.UtcNow;
        var daysRemaining = (int)Math.Max(0, (s.CurrentPeriodEnd - now).TotalDays);
        var isTrialExpired = s.Status == SubscriptionStatus.Trial && s.TrialEndsAt.HasValue && s.TrialEndsAt.Value < now;

        return new TenantSubscriptionDto(
            s.Id,
            s.TenantId,
            s.PlanId,
            s.Plan?.Code ?? "UNKNOWN",
            s.Plan?.Name ?? "Custom Plan",
            s.Plan?.Tier ?? PlanTier.Starter,
            s.Status,
            s.BillingCycle,
            s.StartDate,
            s.CurrentPeriodStart,
            s.CurrentPeriodEnd,
            s.TrialEndsAt,
            s.AutoRenew,
            isTrialExpired,
            daysRemaining);
    }

    private static SubscriptionInvoiceDto MapInvoiceToDto(SubscriptionInvoice i)
    {
        return new SubscriptionInvoiceDto(
            i.Id,
            i.TenantId,
            i.SubscriptionId,
            i.InvoiceNumber,
            i.Amount,
            i.Currency,
            i.Status,
            i.PeriodStart,
            i.PeriodEnd,
            i.PaidAt,
            i.PaymentGateway,
            i.PaymentReference);
    }
}
