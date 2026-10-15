using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;
using BusinessManagement.Modules.Services.Persistence;
using BusinessManagement.Modules.Services.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Services;

public class ServicesLifecycleIntegrationTests
{
    private static (
        ServicesDbContext servicesDb,
        ProjectService projectService,
        TimesheetService timesheetService,
        ServiceBillingService billingService,
        Guid tenantId,
        Guid clientId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var clientId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<ServicesDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var servicesDb = new ServicesDbContext(options, tenantContext, userContext);

        var projectService = new ProjectService(servicesDb, tenantContext, userContext);
        var timesheetService = new TimesheetService(servicesDb, tenantContext, userContext);
        var billingService = new ServiceBillingService(servicesDb, tenantContext, userContext);

        return (servicesDb, projectService, timesheetService, billingService, tenantId, clientId);
    }

    [Fact]
    public async Task FullServicesLifecycle_CreatesProject_LogsTimesheets_ApprovesExpenses_AndGeneratesInvoice()
    {
        var dbName = $"ServicesTestDb_{Guid.NewGuid()}";
        var (servicesDb, projectService, timesheetService, billingService, tenantId, clientId) =
            CreateTestEnvironment(dbName);

        // 1. Create Time & Materials Project
        var project = await projectService.CreateProjectAsync(new CreateProjectRequest(
            ProjectCode: "PRJ-SRV-001",
            Name: "Enterprise Cloud Migration",
            ClientId: clientId,
            ClientName: "Acme Enterprises",
            Type: ProjectType.TimeAndMaterials,
            StartDate: DateTime.UtcNow,
            BudgetHours: 100m,
            BudgetAmount: 15000m,
            DefaultHourlyRate: 150m,
            DefaultCostRate: 70m,
            Description: "AWS to GCP Infrastructure Migration"));

        project.Status.Should().Be(ProjectStatus.Planning);
        project.ProjectCode.Should().Be("PRJ-SRV-001");

        // 2. Add Milestone
        var milestone = await projectService.AddMilestoneAsync(project.Id, new CreateMilestoneRequest(
            Title: "Discovery & Cloud Assessment",
            MilestoneAmount: 2500m,
            DueDate: DateTime.UtcNow.AddDays(14),
            Description: "Discovery documentation deliverable"));

        milestone.Status.Should().Be(MilestoneStatus.Pending);

        // 3. Start Project
        var activeProject = await projectService.UpdateProjectStatusAsync(project.Id, ProjectStatus.Active);
        activeProject.Status.Should().Be(ProjectStatus.Active);

        // 4. Log 2 Timesheets (Billable 10 hrs & Non-billable 2 hrs)
        var t1 = await timesheetService.LogTimesheetAsync(new LogTimesheetRequest(
            ProjectId: project.Id,
            WorkDate: DateTime.UtcNow.AddDays(-2),
            Hours: 10m,
            IsBillable: true,
            Description: "Kubernetes cluster terraforming",
            MilestoneId: milestone.Id));

        var t2 = await timesheetService.LogTimesheetAsync(new LogTimesheetRequest(
            ProjectId: project.Id,
            WorkDate: DateTime.UtcNow.AddDays(-1),
            Hours: 2m,
            IsBillable: false,
            Description: "Internal architecture sync",
            MilestoneId: milestone.Id));

        t1.Status.Should().Be(TimesheetStatus.Draft);
        t2.Status.Should().Be(TimesheetStatus.Draft);

        // 5. Submit and Approve Timesheets
        await timesheetService.SubmitTimesheetAsync(t1.Id);
        await timesheetService.SubmitTimesheetAsync(t2.Id);

        var approvedT1 = await timesheetService.ApproveTimesheetAsync(t1.Id);
        var approvedT2 = await timesheetService.ApproveTimesheetAsync(t2.Id);

        approvedT1.Status.Should().Be(TimesheetStatus.Approved);
        approvedT2.Status.Should().Be(TimesheetStatus.Approved);

        // 6. Log and Approve Project Expense ($200 with 10% markup -> $220 billable)
        var exp = await billingService.LogExpenseClaimAsync(new CreateExpenseClaimRequest(
            ProjectId: project.Id,
            ExpenseDate: DateTime.UtcNow.AddDays(-1),
            Category: "Cloud Services",
            Amount: 200m,
            Currency: "USD",
            IsClientBillable: true,
            MarkupPercent: 10m,
            Description: "Staging VPC bandwidth"));

        exp.Status.Should().Be(ExpenseClaimStatus.Draft);
        await billingService.SubmitExpenseClaimAsync(exp.Id);
        var approvedExp = await billingService.ApproveExpenseClaimAsync(exp.Id);
        approvedExp.Status.Should().Be(ExpenseClaimStatus.Approved);
        approvedExp.BilledAmount.Should().Be(220m);

        // 7. Complete Milestone
        var milestoneEntity = await servicesDb.ProjectMilestones.FindAsync(milestone.Id);
        milestoneEntity!.MarkComplete();
        await servicesDb.SaveChangesAsync();

        // 8. Verify Project Profitability Metrics
        var profitability = await projectService.GetProfitabilityAsync(project.Id);
        profitability.ActualHours.Should().Be(12m);
        profitability.BillableHours.Should().Be(10m);

        // Labor Cost: 12 hrs * 70 = 840, Expense: 200 => Total Cost = 1040
        profitability.LaborCost.Should().Be(840m);
        profitability.ExpenseCost.Should().Be(200m);
        profitability.TotalCost.Should().Be(1040m);

        // Labor Revenue: 10 hrs * 150 = 1500, Expense Revenue = 220 => Total Revenue = 1720
        profitability.LaborRevenue.Should().Be(1500m);
        profitability.ExpenseRevenue.Should().Be(220m);
        profitability.TotalRevenue.Should().Be(1720m);

        // Net Profit: 1720 - 1040 = 680
        profitability.NetProfit.Should().Be(680m);
        profitability.MarginPercent.Should().Be(39.53m); // (680 / 1720) * 100

        // 9. Generate Service Invoice
        var invoiceResult = await billingService.GenerateInvoiceAsync(project.Id, new GenerateServiceInvoiceRequest(
            TimesheetIds: new List<Guid> { t1.Id },
            MilestoneIds: new List<Guid> { milestone.Id },
            ExpenseClaimIds: new List<Guid> { exp.Id },
            InvoiceNotes: "Monthly Cloud Migration Retainer & Hours"));

        invoiceResult.BilledTimesheetsCount.Should().Be(1);
        invoiceResult.BilledMilestonesCount.Should().Be(1);
        invoiceResult.BilledExpensesCount.Should().Be(1);
        invoiceResult.TotalLaborAmount.Should().Be(1500m);
        invoiceResult.TotalMilestoneAmount.Should().Be(2500m);
        invoiceResult.TotalExpenseAmount.Should().Be(220m);
        invoiceResult.TotalInvoiceAmount.Should().Be(4220m); // 1500 + 2500 + 220
        invoiceResult.InvoiceReferenceCode.Should().StartWith("INV-SRV-");

        // 10. Verify Entity Statuses Updated to Billed in DB
        var billedTimesheet = await servicesDb.TimesheetEntries.FindAsync(t1.Id);
        billedTimesheet!.Status.Should().Be(TimesheetStatus.Billed);
        billedTimesheet.SalesInvoiceId.Should().NotBeNull();

        var billedMilestone = await servicesDb.ProjectMilestones.FindAsync(milestone.Id);
        billedMilestone!.Status.Should().Be(MilestoneStatus.Billed);
        billedMilestone.SalesInvoiceId.Should().NotBeNull();

        var billedExpense = await servicesDb.ProjectExpenseClaims.FindAsync(exp.Id);
        billedExpense!.Status.Should().Be(ExpenseClaimStatus.Billed);
        billedExpense.SalesInvoiceId.Should().NotBeNull();
    }
}
