// ─── Enums ────────────────────────────────────────────────────────────────────

export enum EmploymentType { Permanent = 0, Contract = 1, Probation = 2, Apprentice = 3, Intern = 4 }
export enum EmploymentStatus { Active = 0, Resigned = 1, Terminated = 2, Retired = 3, OnLeave = 4 }
export enum Gender { Male = 0, Female = 1, Other = 2, PreferNotToSay = 3 }
export enum MaritalStatus { Single = 0, Married = 1, Divorced = 2, Widowed = 3 }
export enum SalaryBasis { Monthly = 0, Daily = 1, Hourly = 2 }
export enum PayComponentType { Earning = 0, Deduction = 1 }
export enum AttendanceStatus { Present = 0, Absent = 1, HalfDay = 2, WeeklyOff = 3, PublicHoliday = 4, Leave = 5, Late = 6 }
export enum LeaveType { Casual = 0, Sick = 1, Annual = 2, Maternity = 3, Paternity = 4, Unpaid = 5, Compensatory = 6 }
export enum LeaveStatus { Pending = 0, Approved = 1, Rejected = 2, Cancelled = 3 }
export enum PayrollRunStatus { Draft = 0, Processing = 1, Approved = 2, Paid = 3, Reversed = 4 }
export enum PayslipStatus { Generated = 0, Dispatched = 1, Acknowledged = 2 }
export enum TdsRegime { OldRegime = 0, NewRegime = 1 }
export enum StatutoryReturnType { PF = 0, ESI = 1, PT = 2, TDS = 3 }
export enum StatutoryReturnStatus { Pending = 0, Filed = 1, Verified = 2 }

// ─── Employee Models ──────────────────────────────────────────────────────────

export interface EmployeeDto {
  id: string;
  employeeCode: string;
  fullName: string;
  department?: string;
  designation?: string;
  employmentType: EmploymentType;
  status: EmploymentStatus;
  joiningDate: string;
  serviceMonths: number;
  email?: string;
  mobile?: string;
  panNumber?: string;
  tdsRegime: TdsRegime;
}

export interface CreateEmployeeRequest {
  employeeCode: string;
  firstName: string;
  middleName?: string;
  lastName: string;
  dateOfBirth: string;
  gender: Gender;
  maritalStatus: MaritalStatus;
  email?: string;
  mobile?: string;
  department?: string;
  designation?: string;
  location?: string;
  joiningDate: string;
  employmentType: EmploymentType;
  panNumber?: string;
  pfAccountNumber?: string;
  uanNumber?: string;
  esiNumber?: string;
  tdsRegime: TdsRegime;
  bankAccountNumber?: string;
  bankIfscCode?: string;
  bankName?: string;
}

export interface UpdateEmployeeRequest {
  email?: string;
  mobile?: string;
  address?: string;
  department?: string;
  designation?: string;
  status?: EmploymentStatus;
  bankAccountNumber?: string;
  bankIfscCode?: string;
  tdsRegime?: TdsRegime;
}

// ─── Salary Models ────────────────────────────────────────────────────────────

export interface SalaryComponentRequest {
  name: string;
  code: string;
  type: PayComponentType;
  isFixed: boolean;
  fixedAmount?: number;
  formulaExpression?: string;
  isTaxable: boolean;
  includeInPfWage: boolean;
  includeInEsiWage: boolean;
  sortOrder: number;
}

export interface CreateSalaryStructureRequest {
  name: string;
  description?: string;
  basis: SalaryBasis;
  components: SalaryComponentRequest[];
}

export interface AssignSalaryRequest {
  employeeId: string;
  salaryStructureId: string;
  effectiveFrom: string;
  grossMonthlySalary: number;
  remarks?: string;
}

// ─── Attendance Models ────────────────────────────────────────────────────────

export interface MarkAttendanceRequest {
  employeeId: string;
  attendanceDate: string;
  status: AttendanceStatus;
  checkInTime?: string;
  checkOutTime?: string;
  remarks?: string;
}

export interface BulkAttendanceRequest {
  records: MarkAttendanceRequest[];
}

export interface LeaveApplicationRequest {
  employeeId: string;
  leaveType: LeaveType;
  fromDate: string;
  toDate: string;
  isHalfDay: boolean;
  reason: string;
}

export interface MonthlyAttendanceSummary {
  id: string;
  employeeId: string;
  year: number;
  month: number;
  workingDays: number;
  presentDays: number;
  absentDays: number;
  halfDays: number;
  leaveDays: number;
  lateCount: number;
  paidDays: number;
  isFinalized: boolean;
}

// ─── Payroll Run Models ───────────────────────────────────────────────────────

export interface InitiatePayrollRunRequest {
  year: number;
  month: number;
  remarks?: string;
}

export interface PayrollRunSummaryDto {
  id: string;
  runNumber: string;
  monthName: string;
  status: PayrollRunStatus;
  employeeCount: number;
  totalGrossEarnings: number;
  totalDeductions: number;
  totalNetPayable: number;
  totalTdsDeducted: number;
  totalEmployerPfContribution: number;
  createdAt: string;
}

export interface PayslipDto {
  id: string;
  employeeCode: string;
  employeeName: string;
  department?: string;
  workingDays: number;
  paidDays: number;
  absentDays: number;
  lopDays: number;
  grossMonthlySalary: number;
  basicPay: number;
  hra: number;
  specialAllowance: number;
  otherEarnings: number;
  grossEarnings: number;
  employeePf: number;
  employeeEsi: number;
  professionalTax: number;
  tdsDeducted: number;
  lopDeduction: number;
  totalDeductions: number;
  netPayable: number;
  payslipStatus: PayslipStatus;
}

// ─── Statutory Models ─────────────────────────────────────────────────────────

export interface TdsProjectionRequest {
  employeeId: string;
  financialYear: number;
  regime: TdsRegime;
  projectedGrossIncome: number;
  section80C: number;
  section80D: number;
  hraExemption: number;
  otherDeductions: number;
}

export interface StatutoryReturnRequest {
  returnType: StatutoryReturnType;
  year: number;
  month: number;
  amount: number;
  dueDate: string;
}

export interface StatutoryReturn {
  id: string;
  returnType: StatutoryReturnType;
  year: number;
  month: number;
  amount: number;
  status: StatutoryReturnStatus;
  challanNumber?: string;
  dueDate?: string;
  filedOn?: string;
  isLate: boolean;
}
