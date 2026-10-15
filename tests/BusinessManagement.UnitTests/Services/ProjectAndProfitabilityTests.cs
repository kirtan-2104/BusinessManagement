using BusinessManagement.Modules.Services.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Services;

public class ProjectAndProfitabilityTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();

    [Fact]
    public void CreateProject_ValidInput_InitializesInPlanningStatusWithZeroMetrics()
    {
        var project = new Project(
            Guid.NewGuid(),
            _tenantId,
            "PRJ-CLOUD-01",
            "Cloud Migration Architecture",
            _clientId,
            "Acme Corp",
            ProjectType.TimeAndMaterials,
            DateTime.UtcNow,
            budgetHours: 200m,
            budgetAmount: 30000m,
            defaultHourlyRate: 150m,
            defaultCostRate: 75m);

        project.Status.Should().Be(ProjectStatus.Planning);
        project.ProjectCode.Should().Be("PRJ-CLOUD-01");
        project.BudgetHours.Should().Be(200m);
        project.CalculateTotalLoggedHours().Should().Be(0m);
        project.CalculateTotalCost().Should().Be(0m);
        project.CalculateTotalRevenue().Should().Be(0m);
        project.CalculateProfitMargin().Should().Be(0m);
    }

    [Fact]
    public void ProjectStatusTransitions_FollowValidLifecycle()
    {
        var project = new Project(
            Guid.NewGuid(),
            _tenantId,
            "PRJ-DEV-01",
            "Custom ERP Development",
            _clientId,
            "Globex Corp",
            ProjectType.TimeAndMaterials,
            DateTime.UtcNow);

        project.Status.Should().Be(ProjectStatus.Planning);

        project.Start();
        project.Status.Should().Be(ProjectStatus.Active);

        project.Hold();
        project.Status.Should().Be(ProjectStatus.OnHold);

        project.Resume();
        project.Status.Should().Be(ProjectStatus.Active);

        project.Complete();
        project.Status.Should().Be(ProjectStatus.Completed);
        project.EndDate.Should().NotBeNull();
    }

    [Fact]
    public void AddMilestones_CalculatesMilestoneRevenue_Correctly()
    {
        var project = new Project(
            Guid.NewGuid(),
            _tenantId,
            "PRJ-FIXED-01",
            "Fixed-Price Portal",
            _clientId,
            "Initech",
            ProjectType.FixedPrice,
            DateTime.UtcNow);

        var m1 = project.AddMilestone("Discovery & Wireframes", 5000m, DateTime.UtcNow.AddDays(14));
        var m2 = project.AddMilestone("Development & QA", 10000m, DateTime.UtcNow.AddDays(45));

        project.Milestones.Should().HaveCount(2);
        project.CalculateMilestoneRevenue().Should().Be(0m); // none completed yet

        m1.StartProgress();
        m1.Status.Should().Be(MilestoneStatus.InProgress);

        m1.MarkComplete();
        m1.Status.Should().Be(MilestoneStatus.Completed);
        project.CalculateMilestoneRevenue().Should().Be(5000m);

        m2.MarkComplete();
        project.CalculateMilestoneRevenue().Should().Be(15000m);
    }

    [Fact]
    public void ProfitabilityCalculation_TimeAndMaterials_ComputesMarginsAccurately()
    {
        var project = new Project(
            Guid.NewGuid(),
            _tenantId,
            "PRJ-CONSULT-01",
            "Security Audit",
            _clientId,
            "Umbrella Corp",
            ProjectType.TimeAndMaterials,
            DateTime.UtcNow,
            defaultHourlyRate: 200m,
            defaultCostRate: 80m);

        // Add Timesheet 1: 10 hrs billable at 200/hr, cost 80/hr
        var t1 = new TimesheetEntry(
            Guid.NewGuid(), _tenantId, project.Id, Guid.NewGuid(), "Alice",
            DateTime.UtcNow, hours: 10m, isBillable: true, hourlyBillingRate: 200m, hourlyCostRate: 80m,
            description: "Penetration testing");

        // Add Timesheet 2: 5 hrs non-billable (internal prep), cost 80/hr
        var t2 = new TimesheetEntry(
            Guid.NewGuid(), _tenantId, project.Id, Guid.NewGuid(), "Bob",
            DateTime.UtcNow, hours: 5m, isBillable: false, hourlyBillingRate: 200m, hourlyCostRate: 80m,
            description: "Internal team sync");

        // Add Expense: 300 amount with 20% markup -> 360 billable
        var exp = new ProjectExpenseClaim(
            Guid.NewGuid(), _tenantId, project.Id, Guid.NewGuid(), "Alice",
            DateTime.UtcNow, "Travel", amount: 300m, currency: "USD",
            isClientBillable: true, markupPercent: 20m, description: "Site visit taxi");

        // Use reflection to populate internal collections for unit test
        typeof(Project).GetField("_timesheets", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(project, new List<TimesheetEntry> { t1, t2 });

        typeof(Project).GetField("_expenses", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(project, new List<ProjectExpenseClaim> { exp });

        project.CalculateTotalLoggedHours().Should().Be(15m);
        project.CalculateTotalBillableHours().Should().Be(10m);

        // Costs: (10 * 80) + (5 * 80) + 300 = 800 + 400 + 300 = 1500
        project.CalculateTotalLaborCost().Should().Be(1200m);
        project.CalculateTotalExpenseCost().Should().Be(300m);
        project.CalculateTotalCost().Should().Be(1500m);

        // Revenue: (10 * 200) + 360 = 2000 + 360 = 2360
        project.CalculateTotalLaborRevenue().Should().Be(2000m);
        project.CalculateTotalExpenseRevenue().Should().Be(360m);
        project.CalculateTotalRevenue().Should().Be(2360m);

        // Profit: 2360 - 1500 = 860
        // Margin: (860 / 2360) * 100 = 36.44%
        project.CalculateProfitMargin().Should().Be(36.44m);
    }
}
