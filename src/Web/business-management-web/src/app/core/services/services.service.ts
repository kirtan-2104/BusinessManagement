import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  Project,
  CreateProjectRequest,
  CreateMilestoneRequest,
  ProjectMilestone,
  ProjectProfitability,
  TimesheetEntry,
  LogTimesheetRequest,
  ServiceContract,
  CreateServiceContractRequest,
  ProjectExpenseClaim,
  CreateExpenseClaimRequest,
  GenerateServiceInvoiceRequest,
  ServiceInvoiceResult,
  ProjectType,
  ProjectStatus,
  TimesheetStatus,
  ExpenseClaimStatus
} from '../models/services.models';

@Injectable({
  providedIn: 'root'
})
export class ServicesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/services';

  // --- Projects ---
  getProjects(type?: ProjectType, status?: ProjectStatus): Observable<ApiResponse<Project[]>> {
    let params = new HttpParams();
    if (type !== undefined && type !== null) params = params.set('type', type.toString());
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<Project[]>>(`${this.baseUrl}/projects`, { params });
  }

  getProject(id: string): Observable<ApiResponse<Project>> {
    return this.http.get<ApiResponse<Project>>(`${this.baseUrl}/projects/${id}`);
  }

  createProject(request: CreateProjectRequest): Observable<ApiResponse<Project>> {
    return this.http.post<ApiResponse<Project>>(`${this.baseUrl}/projects`, request);
  }

  addMilestone(projectId: string, request: CreateMilestoneRequest): Observable<ApiResponse<ProjectMilestone>> {
    return this.http.post<ApiResponse<ProjectMilestone>>(`${this.baseUrl}/projects/${projectId}/milestones`, request);
  }

  updateProjectStatus(projectId: string, status: ProjectStatus): Observable<ApiResponse<Project>> {
    return this.http.post<ApiResponse<Project>>(`${this.baseUrl}/projects/${projectId}/status?status=${status}`, {});
  }

  getProfitability(projectId: string): Observable<ApiResponse<ProjectProfitability>> {
    return this.http.get<ApiResponse<ProjectProfitability>>(`${this.baseUrl}/projects/${projectId}/profitability`);
  }

  // --- Timesheets ---
  getTimesheets(
    projectId?: string,
    userId?: string,
    status?: TimesheetStatus,
    fromDate?: string,
    toDate?: string
  ): Observable<ApiResponse<TimesheetEntry[]>> {
    let params = new HttpParams();
    if (projectId) params = params.set('projectId', projectId);
    if (userId) params = params.set('userId', userId);
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get<ApiResponse<TimesheetEntry[]>>(`${this.baseUrl}/timesheets`, { params });
  }

  logTimesheet(request: LogTimesheetRequest): Observable<ApiResponse<TimesheetEntry>> {
    return this.http.post<ApiResponse<TimesheetEntry>>(`${this.baseUrl}/timesheets`, request);
  }

  submitTimesheet(id: string): Observable<ApiResponse<TimesheetEntry>> {
    return this.http.post<ApiResponse<TimesheetEntry>>(`${this.baseUrl}/timesheets/${id}/submit`, {});
  }

  approveTimesheet(id: string): Observable<ApiResponse<TimesheetEntry>> {
    return this.http.post<ApiResponse<TimesheetEntry>>(`${this.baseUrl}/timesheets/${id}/approve`, {});
  }

  rejectTimesheet(id: string, reason: string): Observable<ApiResponse<TimesheetEntry>> {
    return this.http.post<ApiResponse<TimesheetEntry>>(`${this.baseUrl}/timesheets/${id}/reject`, { reason });
  }

  // --- Contracts ---
  getContracts(clientId?: string, activeOnly?: boolean): Observable<ApiResponse<ServiceContract[]>> {
    let params = new HttpParams();
    if (clientId) params = params.set('clientId', clientId);
    if (activeOnly !== undefined && activeOnly !== null) params = params.set('activeOnly', activeOnly.toString());
    return this.http.get<ApiResponse<ServiceContract[]>>(`${this.baseUrl}/contracts`, { params });
  }

  createContract(request: CreateServiceContractRequest): Observable<ApiResponse<ServiceContract>> {
    return this.http.post<ApiResponse<ServiceContract>>(`${this.baseUrl}/contracts`, request);
  }

  // --- Expense Claims ---
  getExpenses(projectId?: string, status?: ExpenseClaimStatus): Observable<ApiResponse<ProjectExpenseClaim[]>> {
    let params = new HttpParams();
    if (projectId) params = params.set('projectId', projectId);
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<ProjectExpenseClaim[]>>(`${this.baseUrl}/expenses`, { params });
  }

  logExpense(request: CreateExpenseClaimRequest): Observable<ApiResponse<ProjectExpenseClaim>> {
    return this.http.post<ApiResponse<ProjectExpenseClaim>>(`${this.baseUrl}/expenses`, request);
  }

  submitExpense(id: string): Observable<ApiResponse<ProjectExpenseClaim>> {
    return this.http.post<ApiResponse<ProjectExpenseClaim>>(`${this.baseUrl}/expenses/${id}/submit`, {});
  }

  approveExpense(id: string): Observable<ApiResponse<ProjectExpenseClaim>> {
    return this.http.post<ApiResponse<ProjectExpenseClaim>>(`${this.baseUrl}/expenses/${id}/approve`, {});
  }

  rejectExpense(id: string, reason: string): Observable<ApiResponse<ProjectExpenseClaim>> {
    return this.http.post<ApiResponse<ProjectExpenseClaim>>(`${this.baseUrl}/expenses/${id}/reject`, { reason });
  }

  // --- Invoicing ---
  generateInvoice(projectId: string, request: GenerateServiceInvoiceRequest): Observable<ApiResponse<ServiceInvoiceResult>> {
    return this.http.post<ApiResponse<ServiceInvoiceResult>>(`${this.baseUrl}/projects/${projectId}/generate-invoice`, request);
  }
}
