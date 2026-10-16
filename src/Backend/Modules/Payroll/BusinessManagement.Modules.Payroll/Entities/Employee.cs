using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payroll.Entities;

/// <summary>Employee master record — core HR information for payroll processing.</summary>
public class Employee : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;  // e.g. EMP-0001

    // Personal Info
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{FirstName} {LastName}"
        : $"{FirstName} {MiddleName} {LastName}";

    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public MaritalStatus MaritalStatus { get; set; }
    public string? Nationality { get; set; }
    public string? BloodGroup { get; set; }

    // Contact
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }

    // Employment
    public Guid? DepartmentId { get; set; }
    public string? Department { get; set; }
    public Guid? DesignationId { get; set; }
    public string? Designation { get; set; }
    public Guid? LocationId { get; set; }
    public string? Location { get; set; }
    public Guid? ReportsToEmployeeId { get; set; }

    public DateTime JoiningDate { get; set; }
    public DateTime? ConfirmationDate { get; set; }
    public DateTime? ResignationDate { get; set; }
    public DateTime? LastWorkingDate { get; set; }

    public EmploymentType EmploymentType { get; set; } = EmploymentType.Permanent;
    public EmploymentStatus Status { get; set; } = EmploymentStatus.Active;

    // Statutory (India)
    public string? PanNumber { get; set; }      // Permanent Account Number (TDS)
    public string? AadhaarNumber { get; set; }
    public string? PfAccountNumber { get; set; }   // Provident Fund
    public string? UanNumber { get; set; }          // Universal Account Number (EPF)
    public string? EsiNumber { get; set; }          // Employees' State Insurance
    public TdsRegime TdsRegime { get; set; } = TdsRegime.NewRegime;

    // Bank details
    public string? BankAccountNumber { get; set; }
    public string? BankName { get; set; }
    public string? BankIfscCode { get; set; }
    public string? BankBranch { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public List<SalaryStructureAssignment> SalaryAssignments { get; set; } = [];
    public List<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public List<LeaveApplication> LeaveApplications { get; set; } = [];
    public List<EmployeePayslip> Payslips { get; set; } = [];

    // Domain helpers
    public int AgeInYears => (int)((DateTime.Today - DateOfBirth).TotalDays / 365.25);
    public int ServiceMonths => (int)((DateTime.Today - JoiningDate).TotalDays / 30.44);
}
