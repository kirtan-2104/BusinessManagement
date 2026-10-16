using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payroll.Entities;

/// <summary>Salary structure template defining earning / deduction pay components.</summary>
public class SalaryStructure : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;   // e.g. "Grade A — Executive"
    public string? Description { get; set; }
    public SalaryBasis Basis { get; set; } = SalaryBasis.Monthly;
    public PayFrequency Frequency { get; set; } = PayFrequency.Monthly;
    public bool IsActive { get; set; } = true;

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public List<SalaryComponent> Components { get; set; } = [];
}

/// <summary>A single earning or deduction component within a salary structure.</summary>
public class SalaryComponent : BaseEntity
{
    public Guid SalaryStructureId { get; set; }
    public string Name { get; set; } = string.Empty;    // e.g. "Basic", "HRA", "PF Employee"
    public string Code { get; set; } = string.Empty;    // e.g. "BASIC", "HRA", "PF_EE"
    public PayComponentType Type { get; set; }
    public bool IsFixed { get; set; } = true;           // false = formula-based

    // Fixed amount or percentage of another component
    public decimal? FixedAmount { get; set; }
    public string? FormulaExpression { get; set; }      // e.g. "0.40 * BASIC"

    // Statutory flags
    public bool IsTaxable { get; set; } = true;
    public bool IsStatutoryDeduction { get; set; } = false;
    public bool IncludeInPfWage { get; set; } = false;
    public bool IncludeInEsiWage { get; set; } = false;
    public int SortOrder { get; set; }
}

/// <summary>Assignment of a salary structure to an employee with effective dating.</summary>
public class SalaryStructureAssignment : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid SalaryStructureId { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public decimal GrossMonthlySalary { get; set; }   // CTC or gross agreed
    public string? Remarks { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public Employee? Employee { get; set; }
    public SalaryStructure? SalaryStructure { get; set; }
}
