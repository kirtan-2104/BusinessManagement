using System.Text.Json;
using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.Platform.Subscriptions.Services;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class SubscriptionUnitTests
{
    private class DummyTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; } = Guid.NewGuid();
        public string TenantCode => "TENANT1";
        public string TenantName => "Tenant One";
        public BusinessType BusinessType => BusinessType.Trading;
        public string CurrencyCode => "INR";
        public bool IsActive => true;
        public bool IsModuleActive(string moduleCode) => true;
    }

    private class DummyCurrentUserContext : ICurrentUserContext
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public string? Email => "admin@domain.com";
        public string? FullName => "Admin User";
        public IReadOnlyList<string> Roles => ["Admin"];
        public IReadOnlyList<string> Permissions => ["TENANCY_MANAGE"];
        public IReadOnlyList<Guid> BranchIds => [];
        public IReadOnlyList<Guid> WarehouseIds => [];
        public bool IsAuthenticated => true;
        public bool HasPermission(string permission) => true;
        public bool HasRole(string role) => true;
        public bool HasBranchAccess(Guid branchId) => true;
        public bool HasWarehouseAccess(Guid warehouseId) => true;
    }

    private static SubscriptionDbContext CreateDbContext(ITenantContext tenantContext, ICurrentUserContext userContext)
    {
        var options = new DbContextOptionsBuilder<SubscriptionDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new SubscriptionDbContext(options, tenantContext, userContext);
    }

    [Fact]
    public async Task CreatePlan_UniqueCodeEnforced()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var billingGateway = new SimulatedBillingGateway();
        var service = new SubscriptionService(dbContext, tenantContext, billingGateway);

        var plan1 = await service.CreatePlanAsync(new CreateSubscriptionPlanRequest(
            Code: "STARTER",
            Name: "Starter Tier",
            Tier: PlanTier.Starter,
            Description: "For small traders",
            MonthlyPrice: 999m,
            AnnualPrice: 9990m,
            MaxUsers: 5,
            MaxBranches: 2,
            MaxWarehouses: 2,
            MaxMonthlyTransactions: 1000,
            StorageGb: 10,
            AllowedModules: new List<string> { "Trading", "Finance" }
        ));
        plan1.IsSuccess.Should().BeTrue();

        var plan2 = await service.CreatePlanAsync(new CreateSubscriptionPlanRequest(
            Code: "STARTER",
            Name: "Duplicate Starter",
            Tier: PlanTier.Starter,
            Description: "Duplicate code",
            MonthlyPrice: 999m,
            AnnualPrice: 9990m,
            MaxUsers: 5,
            MaxBranches: 2,
            MaxWarehouses: 2,
            MaxMonthlyTransactions: 1000,
            StorageGb: 10,
            AllowedModules: new List<string> { "Trading" }
        ));

        plan2.IsSuccess.Should().BeFalse();
        plan2.Error.Code.Should().Be("DUPLICATE_PLAN_CODE");
    }

    [Fact]
    public async Task Entitlements_EnforcesUserQuotaLimit()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var entitlementService = new FeatureEntitlementService(dbContext, tenantContext);

        // Seed plan with MaxUsers = 5
        var plan = new SubscriptionPlan(
            Guid.NewGuid(), "STARTER", "Starter", PlanTier.Starter, "Desc",
            999m, 9990m, maxUsers: 5, maxBranches: 2, maxWarehouses: 2,
            maxMonthlyTransactions: 1000, storageGb: 10,
            allowedModulesJson: JsonSerializer.Serialize(new[] { "Trading" }));
        dbContext.Plans.Add(plan);

        var sub = new TenantSubscription(
            Guid.NewGuid(), tenantContext.TenantId, plan.Id,
            SubscriptionStatus.Active, BillingCycle.Monthly,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
        dbContext.Subscriptions.Add(sub);
        await dbContext.SaveChangesAsync();

        // 4 users: allowed
        var canAdd4 = await entitlementService.CheckCanAddUserAsync(tenantContext.TenantId, 4);
        canAdd4.IsSuccess.Should().BeTrue();

        // 5 users (limit reached): cannot add 6th
        var canAdd5 = await entitlementService.CheckCanAddUserAsync(tenantContext.TenantId, 5);
        canAdd5.IsSuccess.Should().BeFalse();
        canAdd5.Error.Code.Should().Be("PLAN_USER_LIMIT_EXCEEDED");
    }

    [Fact]
    public async Task Entitlements_EnforcesBranchAndWarehouseQuotas()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var entitlementService = new FeatureEntitlementService(dbContext, tenantContext);

        var plan = new SubscriptionPlan(
            Guid.NewGuid(), "STARTER", "Starter", PlanTier.Starter, "Desc",
            999m, 9990m, maxUsers: 5, maxBranches: 2, maxWarehouses: 3,
            maxMonthlyTransactions: 1000, storageGb: 10,
            allowedModulesJson: JsonSerializer.Serialize(new[] { "Trading" }));
        dbContext.Plans.Add(plan);

        var sub = new TenantSubscription(
            Guid.NewGuid(), tenantContext.TenantId, plan.Id,
            SubscriptionStatus.Active, BillingCycle.Monthly,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
        dbContext.Subscriptions.Add(sub);
        await dbContext.SaveChangesAsync();

        // Branch check (limit 2)
        (await entitlementService.CheckCanAddBranchAsync(tenantContext.TenantId, 1)).IsSuccess.Should().BeTrue();
        var branchExceeded = await entitlementService.CheckCanAddBranchAsync(tenantContext.TenantId, 2);
        branchExceeded.IsSuccess.Should().BeFalse();
        branchExceeded.Error.Code.Should().Be("PLAN_BRANCH_LIMIT_EXCEEDED");

        // Warehouse check (limit 3)
        (await entitlementService.CheckCanAddWarehouseAsync(tenantContext.TenantId, 2)).IsSuccess.Should().BeTrue();
        var whExceeded = await entitlementService.CheckCanAddWarehouseAsync(tenantContext.TenantId, 3);
        whExceeded.IsSuccess.Should().BeFalse();
        whExceeded.Error.Code.Should().Be("PLAN_WAREHOUSE_LIMIT_EXCEEDED");
    }

    [Fact]
    public async Task Entitlements_EnforcesModuleEntitlementAccess()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var entitlementService = new FeatureEntitlementService(dbContext, tenantContext);

        var plan = new SubscriptionPlan(
            Guid.NewGuid(), "STARTER", "Starter", PlanTier.Starter, "Desc",
            999m, 9990m, maxUsers: 5, maxBranches: 2, maxWarehouses: 2,
            maxMonthlyTransactions: 1000, storageGb: 10,
            allowedModulesJson: JsonSerializer.Serialize(new[] { "Trading", "Finance" }));
        dbContext.Plans.Add(plan);

        var sub = new TenantSubscription(
            Guid.NewGuid(), tenantContext.TenantId, plan.Id,
            SubscriptionStatus.Active, BillingCycle.Monthly,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
        dbContext.Subscriptions.Add(sub);
        await dbContext.SaveChangesAsync();

        // Trading is allowed
        var canTrading = await entitlementService.CheckModuleAccessAsync(tenantContext.TenantId, "Trading");
        canTrading.IsSuccess.Should().BeTrue();

        // Manufacturing is denied
        var canMfg = await entitlementService.CheckModuleAccessAsync(tenantContext.TenantId, "Manufacturing");
        canMfg.IsSuccess.Should().BeFalse();
        canMfg.Error.Code.Should().Be("MODULE_NOT_ENTITLED");
    }

    [Fact]
    public async Task ChangeSubscription_UpgradesPlanAndGeneratesInvoice()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var billingGateway = new SimulatedBillingGateway();
        var service = new SubscriptionService(dbContext, tenantContext, billingGateway);

        var starter = new SubscriptionPlan(
            Guid.NewGuid(), "STARTER", "Starter", PlanTier.Starter, "Desc",
            999m, 9990m, 5, 2, 2, 1000, 10,
            JsonSerializer.Serialize(new[] { "Trading" }));

        var pro = new SubscriptionPlan(
            Guid.NewGuid(), "PRO", "Professional", PlanTier.Professional, "Desc",
            2499m, 24990m, 25, 10, 10, 10000, 50,
            JsonSerializer.Serialize(new[] { "Trading", "Finance", "Customization" }));

        dbContext.Plans.AddRange(starter, pro);

        var sub = new TenantSubscription(
            Guid.NewGuid(), tenantContext.TenantId, starter.Id,
            SubscriptionStatus.Active, BillingCycle.Monthly,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
        dbContext.Subscriptions.Add(sub);
        await dbContext.SaveChangesAsync();

        // Upgrade to PRO
        var upgradeRes = await service.ChangeSubscriptionAsync(new ChangeSubscriptionRequest(pro.Id, BillingCycle.Annual));
        upgradeRes.IsSuccess.Should().BeTrue();
        upgradeRes.Value!.PlanCode.Should().Be("PRO");
        upgradeRes.Value.BillingCycle.Should().Be(BillingCycle.Annual);

        // Check invoice generated
        var invoices = await service.GetInvoicesAsync();
        invoices.IsSuccess.Should().BeTrue();
        invoices.Value.Should().HaveCount(1);
        invoices.Value![0].Amount.Should().Be(24990m);
        invoices.Value[0].Status.Should().Be(InvoiceStatus.Paid);
    }

    [Fact]
    public async Task CancelSubscription_TransitionsStatusToCancelled()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var billingGateway = new SimulatedBillingGateway();
        var service = new SubscriptionService(dbContext, tenantContext, billingGateway);

        var plan = new SubscriptionPlan(
            Guid.NewGuid(), "STARTER", "Starter", PlanTier.Starter, "Desc",
            999m, 9990m, 5, 2, 2, 1000, 10,
            JsonSerializer.Serialize(new[] { "Trading" }));
        dbContext.Plans.Add(plan);

        var sub = new TenantSubscription(
            Guid.NewGuid(), tenantContext.TenantId, plan.Id,
            SubscriptionStatus.Active, BillingCycle.Monthly,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30));
        dbContext.Subscriptions.Add(sub);
        await dbContext.SaveChangesAsync();

        var cancelRes = await service.CancelSubscriptionAsync();
        cancelRes.IsSuccess.Should().BeTrue();
        cancelRes.Value!.Status.Should().Be(SubscriptionStatus.Cancelled);
        cancelRes.Value.AutoRenew.Should().BeFalse();
    }
}
