using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Platform.Subscriptions.DTOs;

public record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name,
    PlanTier Tier,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    string Currency,
    int MaxUsers,
    int MaxBranches,
    int MaxWarehouses,
    int MaxMonthlyTransactions,
    int StorageGb,
    List<string> AllowedModules,
    bool IsActive,
    bool IsPublic);

public record CreateSubscriptionPlanRequest(
    string Code,
    string Name,
    PlanTier Tier,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    int MaxUsers,
    int MaxBranches,
    int MaxWarehouses,
    int MaxMonthlyTransactions,
    int StorageGb,
    List<string> AllowedModules,
    string Currency = "INR",
    bool IsPublic = true);

public record UpdateSubscriptionPlanRequest(
    string Name,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    int MaxUsers,
    int MaxBranches,
    int MaxWarehouses,
    int MaxMonthlyTransactions,
    int StorageGb,
    List<string> AllowedModules,
    bool IsActive,
    bool IsPublic);

public record TenantSubscriptionDto(
    Guid Id,
    Guid TenantId,
    Guid PlanId,
    string PlanCode,
    string PlanName,
    PlanTier PlanTier,
    SubscriptionStatus Status,
    BillingCycle BillingCycle,
    DateTime StartDate,
    DateTime CurrentPeriodStart,
    DateTime CurrentPeriodEnd,
    DateTime? TrialEndsAt,
    bool AutoRenew,
    bool IsTrialExpired,
    int DaysRemaining);

public record ChangeSubscriptionRequest(
    Guid NewPlanId,
    BillingCycle BillingCycle);

public record SubscriptionInvoiceDto(
    Guid Id,
    Guid TenantId,
    Guid SubscriptionId,
    string InvoiceNumber,
    decimal Amount,
    string Currency,
    InvoiceStatus Status,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    DateTime? PaidAt,
    string PaymentGateway,
    string? PaymentReference);

public record EntitlementStatusDto(
    Guid TenantId,
    string PlanCode,
    string PlanName,
    bool IsActive,
    int CurrentUsers,
    int MaxUsers,
    bool HasUserLimitReached,
    int CurrentBranches,
    int MaxBranches,
    bool HasBranchLimitReached,
    int CurrentWarehouses,
    int MaxWarehouses,
    bool HasWarehouseLimitReached,
    List<string> AllowedModules);

public record PlatformOverviewDto(
    int TotalTenants,
    int ActiveTenants,
    int TrialTenants,
    int SuspendedTenants,
    decimal MonthlyRecurringRevenue,
    decimal AnnualRecurringRevenue,
    Dictionary<string, int> PlanDistribution);

public record PlatformTenantSummaryDto(
    Guid TenantId,
    string Code,
    string Name,
    BusinessType BusinessType,
    string Currency,
    bool IsActive,
    DateTime CreatedAt,
    string? PlanCode,
    string? PlanName,
    SubscriptionStatus? SubscriptionStatus,
    DateTime? PeriodEnd);

public record ProvisionTenantRequest(
    string Code,
    string Name,
    BusinessType BusinessType,
    string Currency,
    Guid PlanId,
    BillingCycle BillingCycle,
    string AdminEmail,
    string AdminFullName,
    string AdminPassword);
