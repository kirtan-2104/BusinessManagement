using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Payroll.Entities;

/// <summary>Daily attendance record for an employee.</summary>
public class AttendanceRecord : BaseEntity, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public DateTime AttendanceDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public TimeSpan? CheckInTime { get; set; }
    public TimeSpan? CheckOutTime { get; set; }
    public decimal WorkedHours => (CheckOutTime.HasValue && CheckInTime.HasValue)
        ? (decimal)(CheckOutTime.Value - CheckInTime.Value).TotalHours
        : 0m;
    public bool IsLate { get; set; }
    public bool IsEarlyDeparture { get; set; }
    public string? Remarks { get; set; }
    public string? Source { get; set; }  // Manual, Biometric, Mobile, System

    // Navigation
    public Employee? Employee { get; set; }
}

/// <summary>Monthly attendance summary — computed for payroll processing.</summary>
public class MonthlyAttendanceSummary : BaseEntity, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }

    public int TotalCalendarDays { get; set; }
    public int WorkingDays { get; set; }        // Excludes weekoffs and holidays
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public int HalfDays { get; set; }
    public int LeaveDays { get; set; }
    public int PublicHolidays { get; set; }
    public int LateCount { get; set; }

    /// <summary>Effective paid days = PresentDays + LeaveDays + PublicHolidays + (HalfDays * 0.5)</summary>
    public decimal PaidDays => PresentDays + LeaveDays + PublicHolidays + (HalfDays * 0.5m);

    public bool IsFinalized { get; set; } = false;
    public string? FinalizedBy { get; set; }
    public DateTime? FinalizedAt { get; set; }

    // Navigation
    public Employee? Employee { get; set; }
}

/// <summary>Leave application submitted by employee.</summary>
public class LeaveApplication : BaseEntity, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public LeaveType LeaveType { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public bool IsHalfDay { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Navigation
    public Employee? Employee { get; set; }

    /// <summary>Number of leave days applied (inclusive, excluding weekends not handled here).</summary>
    public int TotalDays => IsHalfDay ? 1 : (int)(ToDate - FromDate).TotalDays + 1;
}

/// <summary>Leave balance per employee per year.</summary>
public class LeaveBalance : BaseEntity, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid EmployeeId { get; set; }
    public LeaveType LeaveType { get; set; }
    public int Year { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal Credited { get; set; }
    public decimal Utilized { get; set; }
    public decimal Lapsed { get; set; }
    public decimal ClosingBalance => OpeningBalance + Credited - Utilized - Lapsed;

    // Navigation
    public Employee? Employee { get; set; }
}
