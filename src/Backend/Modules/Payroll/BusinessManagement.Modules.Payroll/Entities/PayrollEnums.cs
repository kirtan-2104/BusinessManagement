namespace BusinessManagement.Modules.Payroll.Entities;

// ─── Employment ─────────────────────────────────────────────
public enum EmploymentType { Permanent, Contract, Probation, Apprentice, Intern }
public enum EmploymentStatus { Active, Resigned, Terminated, Retired, OnLeave }
public enum Gender { Male, Female, Other, PreferNotToSay }
public enum MaritalStatus { Single, Married, Divorced, Widowed }

// ─── Salary ─────────────────────────────────────────────────
public enum SalaryBasis { Monthly, Daily, Hourly }
public enum PayComponentType { Earning, Deduction }
public enum PayFrequency { Monthly, BiWeekly, Weekly }

// ─── Attendance ──────────────────────────────────────────────
public enum AttendanceStatus { Present, Absent, HalfDay, WeeklyOff, PublicHoliday, Leave, Late }
public enum LeaveType { Casual, Sick, Annual, Maternity, Paternity, Unpaid, Compensatory }
public enum LeaveStatus { Pending, Approved, Rejected, Cancelled }

// ─── Payroll Run ─────────────────────────────────────────────
public enum PayrollRunStatus { Draft, Processing, Approved, Paid, Reversed }
public enum PayslipStatus { Generated, Dispatched, Acknowledged }

// ─── Statutory ───────────────────────────────────────────────
public enum TdsRegime { OldRegime, NewRegime }
public enum StatutoryReturnType { PF, ESI, PT, TDS }
public enum StatutoryReturnStatus { Pending, Filed, Verified }
