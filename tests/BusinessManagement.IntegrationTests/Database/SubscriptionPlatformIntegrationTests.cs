using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.Platform.Subscriptions.Enums;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.Platform.Subscriptions.Services;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class SubscriptionPlatformIntegrationTests
{
    [Fact]
    public async Task PlatformAdmin_ProvisionTenant_CreatesOrganizationWithActiveSubscriptionAndInvoice()
    {
        var dbNameTenancy = Guid.NewGuid().ToString();
        var dbNameSub = Guid.NewGuid().ToString();
        var tContext = new TestTenantContext { TenantId = Guid.NewGuid() };
        var uContext = new TestCurrentUserContext();

        var optTenancy = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbNameTenancy).Options;
        var optSub = new DbContextOptionsBuilder<SubscriptionDbContext>().UseInMemoryDatabase(dbNameSub).Options;

        Guid proPlanId = Guid.NewGuid();
        using (var subDb = new SubscriptionDbContext(optSub, tContext, uContext))
        {
            var plan = new SubscriptionPlan(
                proPlanId, "PRO", "Professional", PlanTier.Professional, "Desc",
                2499m, 24990m, 25, 10, 10, 10000, 50,
                "[\"Trading\", \"Finance\", \"Customization\"]");
            subDb.Plans.Add(plan);
            await subDb.SaveChangesAsync();
        }

        // Provision a new organization
        using (var tenancyDb = new TenancyDbContext(optTenancy, tContext, uContext))
        using (var subDb = new SubscriptionDbContext(optSub, tContext, uContext))
        {
            var lifecycleService = new TenantLifecycleService(tenancyDb, subDb);
            var req = new ProvisionTenantRequest(
                Code: "ACME_CORP",
                Name: "Acme Corporation",
                BusinessType: BusinessType.Trading,
                Currency: "INR",
                PlanId: proPlanId,
                BillingCycle: BillingCycle.Annual,
                AdminEmail: "admin@acme.com",
                AdminFullName: "Acme Admin",
                AdminPassword: "Password123!"
            );

            var res = await lifecycleService.ProvisionTenantAsync(req);
            res.IsSuccess.Should().BeTrue();
            res.Value!.Code.Should().Be("ACME_CORP");
            res.Value.PlanCode.Should().Be("PRO");
            res.Value.SubscriptionStatus.Should().Be(SubscriptionStatus.Active);

            // Verify invoice was created
            var invoice = await subDb.Invoices.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.TenantId == res.Value.TenantId);
            invoice.Should().NotBeNull();
            invoice!.Amount.Should().Be(24990m);
            invoice.Status.Should().Be(InvoiceStatus.Paid);
        }
    }

    [Fact]
    public async Task PlatformAdmin_SuspendAndReactivate_UpdatesTenantAndSubscriptionState()
    {
        var dbNameTenancy = Guid.NewGuid().ToString();
        var dbNameSub = Guid.NewGuid().ToString();
        var tContext = new TestTenantContext { TenantId = Guid.NewGuid() };
        var uContext = new TestCurrentUserContext();

        var optTenancy = new DbContextOptionsBuilder<TenancyDbContext>().UseInMemoryDatabase(dbNameTenancy).Options;
        var optSub = new DbContextOptionsBuilder<SubscriptionDbContext>().UseInMemoryDatabase(dbNameSub).Options;

        Guid planId = Guid.NewGuid();
        Guid tenantId;

        using (var tenancyDb = new TenancyDbContext(optTenancy, tContext, uContext))
        using (var subDb = new SubscriptionDbContext(optSub, tContext, uContext))
        {
            var plan = new SubscriptionPlan(
                planId, "STARTER", "Starter", PlanTier.Starter, "Desc",
                999m, 9990m, 5, 2, 2, 1000, 10, "[\"Trading\"]");
            subDb.Plans.Add(plan);
            await subDb.SaveChangesAsync();

            var lifecycleService = new TenantLifecycleService(tenancyDb, subDb);
            var prov = await lifecycleService.ProvisionTenantAsync(new ProvisionTenantRequest(
                "BETA_ORG", "Beta Org", BusinessType.Trading, "INR", planId, BillingCycle.Monthly,
                "admin@beta.com", "Beta Admin", "Pass123!"));
            tenantId = prov.Value!.TenantId;
        }

        // Suspend
        using (var tenancyDb = new TenancyDbContext(optTenancy, tContext, uContext))
        using (var subDb = new SubscriptionDbContext(optSub, tContext, uContext))
        {
            var lifecycleService = new TenantLifecycleService(tenancyDb, subDb);
            var suspendRes = await lifecycleService.SuspendTenantAsync(tenantId);
            suspendRes.IsSuccess.Should().BeTrue();

            var tenant = await tenancyDb.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId);
            tenant.IsActive.Should().BeFalse();

            var sub = await subDb.Subscriptions.IgnoreQueryFilters().FirstAsync(s => s.TenantId == tenantId);
            sub.Status.Should().Be(SubscriptionStatus.Suspended);
        }

        // Reactivate
        using (var tenancyDb = new TenancyDbContext(optTenancy, tContext, uContext))
        using (var subDb = new SubscriptionDbContext(optSub, tContext, uContext))
        {
            var lifecycleService = new TenantLifecycleService(tenancyDb, subDb);
            var reactivateRes = await lifecycleService.ReactivateTenantAsync(tenantId);
            reactivateRes.IsSuccess.Should().BeTrue();

            var tenant = await tenancyDb.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId);
            tenant.IsActive.Should().BeTrue();

            var sub = await subDb.Subscriptions.IgnoreQueryFilters().FirstAsync(s => s.TenantId == tenantId);
            sub.Status.Should().Be(SubscriptionStatus.Active);
        }
    }

    [Fact]
    public async Task SubscriptionBilling_TenantIsolation_TenantCannotAccessOtherTenantInvoices()
    {
        var dbNameSub = Guid.NewGuid().ToString();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var t1Context = new TestTenantContext { TenantId = tenant1 };
        var t2Context = new TestTenantContext { TenantId = tenant2 };
        var uContext = new TestCurrentUserContext();

        var optSub = new DbContextOptionsBuilder<SubscriptionDbContext>().UseInMemoryDatabase(dbNameSub).Options;

        // Tenant 1 creates a plan and changes subscription, creating invoice
        using (var subDb1 = new SubscriptionDbContext(optSub, t1Context, uContext))
        {
            var plan = new SubscriptionPlan(
                Guid.NewGuid(), "STARTER", "Starter", PlanTier.Starter, "Desc",
                999m, 9990m, 5, 2, 2, 1000, 10, "[\"Trading\"]");
            subDb1.Plans.Add(plan);
            await subDb1.SaveChangesAsync();

            var subService1 = new SubscriptionService(subDb1, t1Context, new SimulatedBillingGateway());
            await subService1.ChangeSubscriptionAsync(new ChangeSubscriptionRequest(plan.Id, BillingCycle.Monthly));

            var invoices1 = await subService1.GetInvoicesAsync();
            invoices1.Value.Should().HaveCount(1);
        }

        // Tenant 2 queries invoices: should see 0 invoices
        using (var subDb2 = new SubscriptionDbContext(optSub, t2Context, uContext))
        {
            var subService2 = new SubscriptionService(subDb2, t2Context, new SimulatedBillingGateway());
            var invoices2 = await subService2.GetInvoicesAsync();
            invoices2.Value.Should().BeEmpty();
        }
    }
}
