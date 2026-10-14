import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  OwnerDashboard,
  StockValuationReport,
  SalesReport,
  PurchaseReport,
  ConsolidatedAgingReport,
  StatutoryTaxReport
} from '../models/reports.models';

@Injectable({
  providedIn: 'root'
})
export class ReportsService {
  private readonly http = inject(HttpClient);

  getOwnerDashboard(period: string = '30d', branchId?: string): Observable<ApiResponse<OwnerDashboard>> {
    let params = new HttpParams().set('period', period);
    if (branchId) {
      params = params.set('branchId', branchId);
    }
    return this.http.get<ApiResponse<OwnerDashboard>>('/api/v1/reports/owner-dashboard', { params });
  }

  getStockValuationReport(
    warehouseId?: string,
    categoryId?: string,
    lowStockOnly: boolean = false
  ): Observable<ApiResponse<StockValuationReport>> {
    let params = new HttpParams().set('lowStockOnly', lowStockOnly ? 'true' : 'false');
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (categoryId) params = params.set('categoryId', categoryId);

    return this.http.get<ApiResponse<StockValuationReport>>('/api/v1/reports/stock-valuation', { params });
  }

  getSalesReport(
    fromDate?: string,
    toDate?: string,
    customerId?: string,
    branchId?: string
  ): Observable<ApiResponse<SalesReport>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    if (customerId) params = params.set('customerId', customerId);
    if (branchId) params = params.set('branchId', branchId);

    return this.http.get<ApiResponse<SalesReport>>('/api/v1/reports/sales', { params });
  }

  getPurchaseReport(
    fromDate?: string,
    toDate?: string,
    supplierId?: string,
    branchId?: string
  ): Observable<ApiResponse<PurchaseReport>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    if (supplierId) params = params.set('supplierId', supplierId);
    if (branchId) params = params.set('branchId', branchId);

    return this.http.get<ApiResponse<PurchaseReport>>('/api/v1/reports/purchases', { params });
  }

  getAgingReport(
    type: string = 'All',
    asOfDate?: string,
    branchId?: string
  ): Observable<ApiResponse<ConsolidatedAgingReport>> {
    let params = new HttpParams().set('type', type);
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    if (branchId) params = params.set('branchId', branchId);

    return this.http.get<ApiResponse<ConsolidatedAgingReport>>('/api/v1/reports/aging', { params });
  }

  getTaxSummaryReport(
    fromDate?: string,
    toDate?: string,
    branchId?: string
  ): Observable<ApiResponse<StatutoryTaxReport>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    if (branchId) params = params.set('branchId', branchId);

    return this.http.get<ApiResponse<StatutoryTaxReport>>('/api/v1/reports/tax-summary', { params });
  }
}
