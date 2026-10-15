using BusinessManagement.Modules.Services.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Services;

public class TimesheetAndBillingLifecycleTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _projectId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact]
    public void Timesheet_Lifecycle_Draft_Submit_Approve()
    {
        var entry = new TimesheetEntry(
            Guid.NewGuid(),
            _tenantId,
            _projectId,
            _userId,
            "John Doe",
            DateTime.UtcNow,
            hours: 8m,
            isBillable: true,
            hourlyBillingRate: 120m,
            hourlyCostRate: 60m,
            description: "Backend architecture review");

        entry.Status.Should().Be(TimesheetStatus.Draft);
        entry.TotalBillingAmount.Should().Be(960m);
        entry.TotalCostAmount.Should().Be(480m);

        entry.Submit();
        entry.Status.Should().Be(TimesheetStatus.Submitted);

        var approverId = Guid.NewGuid();
        entry.Approve(approverId);
        entry.Status.Should().Be(TimesheetStatus.Approved);
        entry.ApprovedByUserId.Should().Be(approverId);
        entry.ApprovedAt.Should().NotBeNull();

        var invoiceId = Guid.NewGuid();
        entry.MarkBilled(invoiceId);
        entry.Status.Should().Be(TimesheetStatus.Billed);
        entry.SalesInvoiceId.Should().Be(invoiceId);
    }

    [Fact]
    public void Timesheet_Rejection_TransitionsStatusAndRecordsReason()
    {
        var entry = new TimesheetEntry(
            Guid.NewGuid(),
            _tenantId,
            _projectId,
            _userId,
            "Jane Smith",
            DateTime.UtcNow,
            hours: 4m,
            isBillable: true,
            hourlyBillingRate: 100m,
            hourlyCostRate: 50m,
            description: "Bug fixes");

        entry.Submit();
        entry.Reject("Insufficient description of tasks performed");

        entry.Status.Should().Be(TimesheetStatus.Rejected);
        entry.RejectionReason.Should().Be("Insufficient description of tasks performed");

        // Can re-submit after fixing
        entry.Submit();
        entry.Status.Should().Be(TimesheetStatus.Submitted);
        entry.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void ExpenseClaim_MarkupCalculation_AndLifecycle()
    {
        var claim = new ProjectExpenseClaim(
            Guid.NewGuid(),
            _tenantId,
            _projectId,
            _userId,
            "Alice",
            DateTime.UtcNow,
            "Software",
            amount: 500m,
            currency: "USD",
            isClientBillable: true,
            markupPercent: 15m,
            description: "Annual Cloud Hosting License");

        claim.Status.Should().Be(ExpenseClaimStatus.Draft);
        claim.Amount.Should().Be(500m);
        claim.BilledAmount.Should().Be(575m); // 500 * 1.15

        claim.Submit();
        claim.Status.Should().Be(ExpenseClaimStatus.Submitted);

        var approverId = Guid.NewGuid();
        claim.Approve(approverId);
        claim.Status.Should().Be(ExpenseClaimStatus.Approved);
        claim.ApprovedByUserId.Should().Be(approverId);

        var invoiceId = Guid.NewGuid();
        claim.MarkBilled(invoiceId);
        claim.Status.Should().Be(ExpenseClaimStatus.Billed);
        claim.SalesInvoiceId.Should().Be(invoiceId);
    }

    [Fact]
    public void ServiceContract_Renewal_UpdatesEndDateAndAmount()
    {
        var startDate = DateTime.UtcNow;
        var endDate = startDate.AddMonths(6);

        var contract = new ServiceContract(
            Guid.NewGuid(),
            _tenantId,
            "CNT-2026-001",
            Guid.NewGuid(),
            "MegaCorp",
            "Monthly Maintenance Retainer",
            startDate,
            endDate,
            retainerAmount: 2500m,
            billingCycle: BillingCycle.Monthly);

        contract.IsActive.Should().BeTrue();
        contract.RetainerAmount.Should().Be(2500m);

        var renewalEnd = endDate.AddMonths(12);
        contract.Renew(renewalEnd, newRetainerAmount: 3000m);

        contract.EndDate.Should().Be(renewalEnd);
        contract.RetainerAmount.Should().Be(3000m);
        contract.IsActive.Should().BeTrue();

        contract.Terminate();
        contract.IsActive.Should().BeFalse();
    }
}
