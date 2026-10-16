import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  EmployeeDto,
  CreateEmployeeRequest,
  UpdateEmployeeRequest,
  CreateSalaryStructureRequest,
  AssignSalaryRequest,
  MarkAttendanceRequest,
  BulkAttendanceRequest,
  LeaveApplicationRequest,
  MonthlyAttendanceSummary,
  InitiatePayrollRunRequest,
  PayrollRunSummaryDto,
  PayslipDto,
  TdsProjectionRequest,
  StatutoryReturnRequest,
  StatutoryReturn,
  EmploymentStatus
} from '../models/payroll.models';

@Injectable({
  providedIn: 'root'
})
export class PayrollService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/payroll';

  // --- Employees ---
  getEmployees(status?: EmploymentStatus, department?: string): Observable<ApiResponse<EmployeeDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    if (department) params = params.set('department', department);
    return this.http.get<ApiResponse<EmployeeDto[]>>(`${this.baseUrl}/employees`, { params });
  }

  getEmployee(id: string): Observable<ApiResponse<EmployeeDto>> {
    return this.http.get<ApiResponse<EmployeeDto>>(`${this.baseUrl}/employees/${id}`);
  }

  createEmployee(request: CreateEmployeeRequest): Observable<ApiResponse<EmployeeDto>> {
    return this.http.post<ApiResponse<EmployeeDto>>(`${this.baseUrl}/employees`, request);
  }

  updateEmployee(id: string, request: UpdateEmployeeRequest): Observable<ApiResponse<EmployeeDto>> {
    return this.http.put<ApiResponse<EmployeeDto>>(`${this.baseUrl}/employees/${id}`, request);
  }

  terminateEmployee(id: string, lastWorkingDate: string, reason: string): Observable<ApiResponse<boolean>> {
    const params = new HttpParams()
      .set('lastWorkingDate', lastWorkingDate)
      .set('reason', reason);
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/employees/${id}/terminate`, {}, { params });
  }

  // --- Salary Structures ---
  createSalaryStructure(request: CreateSalaryStructureRequest): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/salary-structures`, request);
  }

  assignSalaryStructure(request: AssignSalaryRequest): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/salary-structures/assign`, request);
  }

  // --- Attendance & Leave ---
  markAttendance(request: MarkAttendanceRequest): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/attendance`, request);
  }

  bulkMarkAttendance(request: BulkAttendanceRequest): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/attendance/bulk`, request);
  }

  finalizeMonthlyAttendance(employeeId: string, year: number, month: number): Observable<ApiResponse<MonthlyAttendanceSummary>> {
    const params = new HttpParams()
      .set('employeeId', employeeId)
      .set('year', year.toString())
      .set('month', month.toString());
    return this.http.post<ApiResponse<MonthlyAttendanceSummary>>(`${this.baseUrl}/attendance/finalize`, {}, { params });
  }

  applyLeave(request: LeaveApplicationRequest): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/leave-applications`, request);
  }

  approveLeave(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/leave-applications/${id}/approve`, {});
  }

  rejectLeave(id: string, rejectionReason: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/leave-applications/${id}/reject`, { rejectionReason });
  }

  // --- Payroll Runs ---
  getPayrollRuns(year?: number): Observable<ApiResponse<PayrollRunSummaryDto[]>> {
    let params = new HttpParams();
    if (year) params = params.set('year', year.toString());
    return this.http.get<ApiResponse<PayrollRunSummaryDto[]>>(`${this.baseUrl}/payroll-runs`, { params });
  }

  getPayrollRun(id: string): Observable<ApiResponse<PayrollRunSummaryDto>> {
    return this.http.get<ApiResponse<PayrollRunSummaryDto>>(`${this.baseUrl}/payroll-runs/${id}`);
  }

  initiatePayrollRun(request: InitiatePayrollRunRequest): Observable<ApiResponse<PayrollRunSummaryDto>> {
    return this.http.post<ApiResponse<PayrollRunSummaryDto>>(`${this.baseUrl}/payroll-runs`, request);
  }

  approvePayrollRun(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/payroll-runs/${id}/approve`, {});
  }

  markPayrollPaid(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/payroll-runs/${id}/mark-paid`, {});
  }

  reversePayrollRun(id: string, reason: string): Observable<ApiResponse<boolean>> {
    const params = new HttpParams().set('reason', reason);
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/payroll-runs/${id}/reverse`, {}, { params });
  }

  getPayslips(runId: string): Observable<ApiResponse<PayslipDto[]>> {
    return this.http.get<ApiResponse<PayslipDto[]>>(`${this.baseUrl}/payroll-runs/${runId}/payslips`);
  }

  getPayslip(id: string): Observable<ApiResponse<PayslipDto>> {
    return this.http.get<ApiResponse<PayslipDto>>(`${this.baseUrl}/payslips/${id}`);
  }

  // --- Statutory ---
  createTdsProjection(request: TdsProjectionRequest): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/tds-projections`, request);
  }

  createStatutoryReturn(request: StatutoryReturnRequest): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/statutory-returns`, request);
  }

  fileStatutoryReturn(id: string, challanNumber: string, referenceNumber: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/statutory-returns/${id}/file`, { challanNumber, referenceNumber });
  }

  getPendingStatutoryReturns(): Observable<ApiResponse<StatutoryReturn[]>> {
    return this.http.get<ApiResponse<StatutoryReturn[]>>(`${this.baseUrl}/statutory-returns/pending`);
  }
}
