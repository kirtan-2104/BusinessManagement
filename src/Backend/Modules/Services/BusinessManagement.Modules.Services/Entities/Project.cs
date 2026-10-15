using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Services.Entities;

public class Project : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<ProjectMilestone> _milestones = new();
    private readonly List<TimesheetEntry> _timesheets = new();
    private readonly List<ProjectExpenseClaim> _expenses = new();

    public Guid TenantId { get; set; }
    public string ProjectCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid ClientId { get; private set; }
    public string ClientName { get; private set; } = string.Empty;
    public ProjectType Type { get; private set; } = ProjectType.TimeAndMaterials;
    public ProjectStatus Status { get; private set; } = ProjectStatus.Planning;
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public decimal BudgetHours { get; private set; }
    public decimal BudgetAmount { get; private set; }
    public decimal DefaultHourlyRate { get; private set; }
    public decimal DefaultCostRate { get; private set; }

    public IReadOnlyCollection<ProjectMilestone> Milestones => _milestones.AsReadOnly();
    public IReadOnlyCollection<TimesheetEntry> Timesheets => _timesheets.AsReadOnly();
    public IReadOnlyCollection<ProjectExpenseClaim> Expenses => _expenses.AsReadOnly();

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    private Project() { }

    public Project(
        Guid id,
        Guid tenantId,
        string projectCode,
        string name,
        Guid clientId,
        string clientName,
        ProjectType type,
        DateTime startDate,
        DateTime? endDate = null,
        decimal budgetHours = 0m,
        decimal budgetAmount = 0m,
        decimal defaultHourlyRate = 0m,
        decimal defaultCostRate = 0m,
        string? description = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        ProjectCode = string.IsNullOrWhiteSpace(projectCode) ? throw new ArgumentException("Project code required.", nameof(projectCode)) : projectCode.Trim().ToUpperInvariant();
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Project name required.", nameof(name)) : name.Trim();
        ClientId = clientId;
        ClientName = string.IsNullOrWhiteSpace(clientName) ? throw new ArgumentException("Client name required.", nameof(clientName)) : clientName.Trim();
        Type = type;
        StartDate = startDate;
        EndDate = endDate;
        BudgetHours = budgetHours < 0 ? 0 : budgetHours;
        BudgetAmount = budgetAmount < 0 ? 0 : budgetAmount;
        DefaultHourlyRate = defaultHourlyRate < 0 ? 0 : defaultHourlyRate;
        DefaultCostRate = defaultCostRate < 0 ? 0 : defaultCostRate;
        Description = description?.Trim();
        Status = ProjectStatus.Planning;
    }

    public ProjectMilestone AddMilestone(string title, decimal amount, DateTime dueDate, string? description = null)
    {
        var milestone = new ProjectMilestone(Guid.NewGuid(), TenantId, Id, title, amount, dueDate, description);
        _milestones.Add(milestone);
        return milestone;
    }

    public void Start()
    {
        if (Status == ProjectStatus.Completed || Status == ProjectStatus.Cancelled)
            throw new InvalidOperationException($"Cannot start project in status {Status}.");

        Status = ProjectStatus.Active;
    }

    public void Hold()
    {
        if (Status != ProjectStatus.Active)
            throw new InvalidOperationException("Only active projects can be put on hold.");

        Status = ProjectStatus.OnHold;
    }

    public void Resume()
    {
        if (Status != ProjectStatus.OnHold)
            throw new InvalidOperationException("Only on-hold projects can be resumed.");

        Status = ProjectStatus.Active;
    }

    public void Complete()
    {
        if (Status == ProjectStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete a cancelled project.");

        Status = ProjectStatus.Completed;
        if (!EndDate.HasValue || EndDate.Value > DateTime.UtcNow)
        {
            EndDate = DateTime.UtcNow;
        }
    }

    public void Cancel()
    {
        Status = ProjectStatus.Cancelled;
    }

    public decimal CalculateTotalLoggedHours() => _timesheets.Sum(t => t.Hours);

    public decimal CalculateTotalBillableHours() => _timesheets.Where(t => t.IsBillable).Sum(t => t.Hours);

    public decimal CalculateTotalLaborCost() => _timesheets.Sum(t => t.TotalCostAmount);

    public decimal CalculateTotalLaborRevenue() => _timesheets.Sum(t => t.TotalBillingAmount);

    public decimal CalculateTotalExpenseCost() => _expenses.Sum(e => e.Amount);

    public decimal CalculateTotalExpenseRevenue() => _expenses.Sum(e => e.BilledAmount);

    public decimal CalculateMilestoneRevenue() => _milestones.Where(m => m.Status == MilestoneStatus.Completed || m.Status == MilestoneStatus.Billed).Sum(m => m.MilestoneAmount);

    public decimal CalculateTotalCost() => CalculateTotalLaborCost() + CalculateTotalExpenseCost();

    public decimal CalculateTotalRevenue()
    {
        if (Type == ProjectType.FixedPrice)
        {
            return CalculateMilestoneRevenue() + CalculateTotalExpenseRevenue();
        }
        return CalculateTotalLaborRevenue() + CalculateTotalExpenseRevenue();
    }

    public decimal CalculateProfitMargin()
    {
        var revenue = CalculateTotalRevenue();
        if (revenue <= 0) return 0m;
        var profit = revenue - CalculateTotalCost();
        return Math.Round((profit / revenue) * 100m, 2);
    }
}
