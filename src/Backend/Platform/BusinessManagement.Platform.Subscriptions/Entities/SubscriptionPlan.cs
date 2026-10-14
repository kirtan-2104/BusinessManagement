using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Subscriptions.Entities;

public class SubscriptionPlan : Entity<Guid>, IAuditableEntity, ISoftDeletable
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public PlanTier Tier { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal MonthlyPrice { get; private set; }
    public decimal AnnualPrice { get; private set; }
    public string Currency { get; private set; } = "INR";
    public int MaxUsers { get; private set; }
    public int MaxBranches { get; private set; }
    public int MaxWarehouses { get; private set; }
    public int MaxMonthlyTransactions { get; private set; }
    public int StorageGb { get; private set; }
    public string AllowedModulesJson { get; private set; } = "[]";
    public bool IsActive { get; private set; } = true;
    public bool IsPublic { get; private set; } = true;

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    protected SubscriptionPlan() { }

    public SubscriptionPlan(
        Guid id,
        string code,
        string name,
        PlanTier tier,
        string description,
        decimal monthlyPrice,
        decimal annualPrice,
        int maxUsers,
        int maxBranches,
        int maxWarehouses,
        int maxMonthlyTransactions,
        int storageGb,
        string allowedModulesJson,
        string currency = "INR",
        bool isPublic = true) : base(id)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Tier = tier;
        Description = description.Trim();
        MonthlyPrice = monthlyPrice;
        AnnualPrice = annualPrice;
        MaxUsers = maxUsers;
        MaxBranches = maxBranches;
        MaxWarehouses = maxWarehouses;
        MaxMonthlyTransactions = maxMonthlyTransactions;
        StorageGb = storageGb;
        AllowedModulesJson = allowedModulesJson;
        Currency = currency.Trim().ToUpperInvariant();
        IsActive = true;
        IsPublic = isPublic;
    }

    public void UpdatePricing(decimal monthlyPrice, decimal annualPrice)
    {
        MonthlyPrice = monthlyPrice;
        AnnualPrice = annualPrice;
    }

    public void UpdateQuotas(int maxUsers, int maxBranches, int maxWarehouses, int maxMonthlyTransactions, int storageGb)
    {
        MaxUsers = maxUsers;
        MaxBranches = maxBranches;
        MaxWarehouses = maxWarehouses;
        MaxMonthlyTransactions = maxMonthlyTransactions;
        StorageGb = storageGb;
    }

    public void SetAllowedModules(string modulesJson)
    {
        AllowedModulesJson = modulesJson;
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}
