import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  SupplierPayment,
  CreateSupplierPaymentRequest,
  ReversePaymentRequest,
  ReceivablesSummary,
  CustomerAgingItem,
  CustomerStatement,
  PayablesSummary,
  SupplierAgingItem,
  SupplierStatement,
  ExpenseCategory,
  CreateExpenseCategoryRequest,
  ExpenseEntry,
  CreateExpenseRequest,
  ExpenseFilter,
  ExpenseAnalytics
} from '../models/payment.models';

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private readonly http = inject(HttpClient);

  // --- Supplier Payments ---
  getSupplierPayments(supplierId?: string, page: number = 1, pageSize: number = 20): Observable<ApiResponse<SupplierPayment[]>> {
    let params = new HttpParams().set('page', page.toString()).set('pageSize', pageSize.toString());
    if (supplierId) params = params.set('supplierId', supplierId);
    return this.http.get<ApiResponse<SupplierPayment[]>>('/api/v1/supplier-payments', { params });
  }

  getSupplierPaymentById(id: string): Observable<ApiResponse<SupplierPayment>> {
    return this.http.get<ApiResponse<SupplierPayment>>(`/api/v1/supplier-payments/${id}`);
  }

  createSupplierPayment(request: CreateSupplierPaymentRequest): Observable<ApiResponse<SupplierPayment>> {
    return this.http.post<ApiResponse<SupplierPayment>>('/api/v1/supplier-payments', request);
  }

  reverseSupplierPayment(id: string, request: ReversePaymentRequest): Observable<ApiResponse<SupplierPayment>> {
    return this.http.post<ApiResponse<SupplierPayment>>(`/api/v1/supplier-payments/${id}/reverse`, request);
  }

  // --- Receivables & Aging ---
  getReceivablesSummary(): Observable<ApiResponse<ReceivablesSummary>> {
    return this.http.get<ApiResponse<ReceivablesSummary>>('/api/v1/receivables/summary');
  }

  getCustomerAging(asOfDate?: string): Observable<ApiResponse<CustomerAgingItem[]>> {
    let params = new HttpParams();
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    return this.http.get<ApiResponse<CustomerAgingItem[]>>('/api/v1/receivables/aging', { params });
  }

  getCustomerStatement(customerId: string, fromDate?: string, toDate?: string): Observable<ApiResponse<CustomerStatement>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get<ApiResponse<CustomerStatement>>(`/api/v1/receivables/customers/${customerId}/statement`, { params });
  }

  // --- Payables & Aging ---
  getPayablesSummary(): Observable<ApiResponse<PayablesSummary>> {
    return this.http.get<ApiResponse<PayablesSummary>>('/api/v1/payables/summary');
  }

  getSupplierAging(asOfDate?: string): Observable<ApiResponse<SupplierAgingItem[]>> {
    let params = new HttpParams();
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    return this.http.get<ApiResponse<SupplierAgingItem[]>>('/api/v1/payables/aging', { params });
  }

  getSupplierStatement(supplierId: string, fromDate?: string, toDate?: string): Observable<ApiResponse<SupplierStatement>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get<ApiResponse<SupplierStatement>>(`/api/v1/payables/suppliers/${supplierId}/statement`, { params });
  }

  // --- Expenses ---
  getExpenseCategories(includeInactive: boolean = false): Observable<ApiResponse<ExpenseCategory[]>> {
    const params = new HttpParams().set('includeInactive', includeInactive.toString());
    return this.http.get<ApiResponse<ExpenseCategory[]>>('/api/v1/expenses/categories', { params });
  }

  createExpenseCategory(request: CreateExpenseCategoryRequest): Observable<ApiResponse<ExpenseCategory>> {
    return this.http.post<ApiResponse<ExpenseCategory>>('/api/v1/expenses/categories', request);
  }

  getExpenses(filter?: ExpenseFilter): Observable<ApiResponse<ExpenseEntry[]>> {
    let params = new HttpParams()
      .set('page', (filter?.page ?? 1).toString())
      .set('pageSize', (filter?.pageSize ?? 20).toString());

    if (filter?.branchId) params = params.set('branchId', filter.branchId);
    if (filter?.categoryId) params = params.set('categoryId', filter.categoryId);
    if (filter?.status) params = params.set('status', filter.status.toString());
    if (filter?.fromDate) params = params.set('fromDate', filter.fromDate);
    if (filter?.toDate) params = params.set('toDate', filter.toDate);

    return this.http.get<ApiResponse<ExpenseEntry[]>>('/api/v1/expenses', { params });
  }

  getExpenseById(id: string): Observable<ApiResponse<ExpenseEntry>> {
    return this.http.get<ApiResponse<ExpenseEntry>>(`/api/v1/expenses/${id}`);
  }

  createExpense(request: CreateExpenseRequest): Observable<ApiResponse<ExpenseEntry>> {
    return this.http.post<ApiResponse<ExpenseEntry>>('/api/v1/expenses', request);
  }

  approveExpense(id: string): Observable<ApiResponse<ExpenseEntry>> {
    return this.http.post<ApiResponse<ExpenseEntry>>(`/api/v1/expenses/${id}/approve`, {});
  }

  cancelExpense(id: string, reason: string): Observable<ApiResponse<ExpenseEntry>> {
    return this.http.post<ApiResponse<ExpenseEntry>>(`/api/v1/expenses/${id}/cancel`, { reason });
  }

  getExpenseAnalytics(fromDate?: string, toDate?: string): Observable<ApiResponse<ExpenseAnalytics>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get<ApiResponse<ExpenseAnalytics>>('/api/v1/expenses/analytics/summary', { params });
  }
}
