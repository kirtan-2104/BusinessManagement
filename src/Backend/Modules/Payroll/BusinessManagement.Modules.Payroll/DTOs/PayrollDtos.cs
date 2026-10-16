using BusinessManagement.Modules.Payroll.Entities;

namespace BusinessManagement.Modules.Payroll.DTOs;

// ─── Employee DTOs ────────────────────────────────────────────────────────────

public record CreateEmployeeRequest(
    string EmployeeCode,
    string FirstName,
    string? MiddleName,
    string LastName,
    DateTime DateOfBirth,
    Gender Gender,
    MaritalStatus MaritalStatus,
    string? Email,
    string? Mobile,
    string? Department,
    string? Designation,
    string? Location,
    DateTime JoiningDate,
    EmploymentType EmploymentType,
    string? PanNumber,
    string? PfAccountNumber,
    string? UanNumber,
    string? EsiNumber,
    TdsRegime TdsRegime,
    string? BankAccountNumber,
    string? BankIfscCode,
    string? BankName
);

public record UpdateEmployeeRequest(
    string? Email,
    string? Mobile,
    string? Address,
    string? Department,
    string? Designation,
    EmploymentStatus? Status,
    string? BankAccountNumber,
    string? BankIfscCode,
    TdsRegime? TdsRegime
);

public record EmployeeDto(
    Guid Id,
    string EmployeeCode,
    string FullName,
    string? Department,
    string? Designation,
    EmploymentType EmploymentType,
    EmploymentStatus Status,
    DateTime JoiningDate,
    int ServiceMonths,
    string? Email,
    string? Mobile,
    string? PanNumber,
    TdsRegime TdsRegime
);

// ─── Salary Structure DTOs ────────────────────────────────────────────────────

public record CreateSalaryStructureRequest(
    string Name,
    string? Description,
    SalaryBasis Basis,
    List<SalaryComponentRequest> Components
);

public record SalaryComponentRequest(
    string Name,
    string Code,
    PayComponentType Type,
    bool IsFixed,
    decimal? FixedAmount,
    string? FormulaExpression,
    bool IsTaxable,
    bool IncludeInPfWage,
    bool IncludeInEsiWage,
    int SortOrder
);

public record AssignSalaryRequest(
    Guid EmployeeId,
    Guid SalaryStructureId,
    DateTime EffectiveFrom,
    decimal GrossMonthlySalary,
    string? Remarks
);

// ─── Attendance DTOs ──────────────────────────────────────────────────────────

public record MarkAttendanceRequest(
    Guid EmployeeId,
    DateTime AttendanceDate,
    AttendanceStatus Status,
    TimeSpan? CheckInTime,
    TimeSpan? CheckOutTime,
    string? Remarks
);

public record BulkAttendanceRequest(List<MarkAttendanceRequest> Records);

public record LeaveApplicationRequest(
    Guid EmployeeId,
    LeaveType LeaveType,
    DateTime FromDate,
    DateTime ToDate,
    bool IsHalfDay,
    string Reason
);

public record ApproveLeaveRequest(string? Remarks);
public record RejectLeaveRequest(string RejectionReason);

// ─── Payroll Run DTOs ─────────────────────────────────────────────────────────

public record InitiatePayrollRunRequest(
    int Year,
    int Month,
    string? Remarks
);

public record PayrollRunSummaryDto(
    Guid Id,
    string RunNumber,
    string MonthName,
    PayrollRunStatus Status,
    int EmployeeCount,
    decimal TotalGrossEarnings,
    decimal TotalDeductions,
    decimal TotalNetPayable,
    decimal TotalTdsDeducted,
    decimal TotalEmployerPfContribution,
    DateTime CreatedAt
);

public record PayslipDto(
    Guid Id,
    string EmployeeCode,
    string EmployeeName,
    string? Department,
    int WorkingDays,
    decimal PaidDays,
    int AbsentDays,
    int LopDays,
    decimal GrossMonthlySalary,
    decimal BasicPay,
    decimal Hra,
    decimal SpecialAllowance,
    decimal OtherEarnings,
    decimal GrossEarnings,
    decimal EmployeePf,
    decimal EmployeeEsi,
    decimal ProfessionalTax,
    decimal TdsDeducted,
    decimal LopDeduction,
    decimal TotalDeductions,
    decimal NetPayable,
    PayslipStatus PayslipStatus
);

// ─── TDS / Statutory DTOs ─────────────────────────────────────────────────────

public record TdsProjectionRequest(
    Guid EmployeeId,
    int FinancialYear,
    TdsRegime Regime,
    decimal ProjectedGrossIncome,
    decimal Section80C,
    decimal Section80D,
    decimal HraExemption,
    decimal OtherDeductions
);

public record StatutoryReturnRequest(
    StatutoryReturnType ReturnType,
    int Year,
    int Month,
    decimal Amount,
    DateTime DueDate
);

public record FileStatutoryReturnRequest(
    string ChallanNumber,
    string ReferenceNumber
);
