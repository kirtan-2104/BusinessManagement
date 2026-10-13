import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse, PagedResult } from '../models/auth.models';
import {
  StockMovement,
  ProductStockSummary,
  StockLedgerReport,
  StockReconciliationReport,
  WarehouseTransfer,
  CreateWarehouseTransferRequest,
  StockAdjustment,
  CreateStockAdjustmentRequest,
  RecordOpeningBalanceRequest
} from '../models/inventory.models';

@Injectable({
  providedIn: 'root'
})
export class InventoryService {
  private readonly http = inject(HttpClient);

  // --- Real-time On-Hand Stock Summary ---
  getStockSummary(
    warehouseId?: string,
    categoryId?: string,
    search?: string
  ): Observable<ApiResponse<ProductStockSummary[]>> {
    let params = new HttpParams();
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (categoryId) params = params.set('categoryId', categoryId);
    if (search) params = params.set('search', search);

    return this.http.get<ApiResponse<ProductStockSummary[]>>('/api/v1/inventory/stock', { params });
  }

  // --- Movements Log ---
  getMovements(
    warehouseId?: string,
    productId?: string,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<PagedResult<StockMovement>>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (productId) params = params.set('productId', productId);

    return this.http.get<ApiResponse<PagedResult<StockMovement>>>('/api/v1/inventory/movements', { params });
  }

  // --- Stock Ledger Drilldown ---
  getStockLedger(
    warehouseId: string,
    productId: string,
    fromDate?: string,
    toDate?: string
  ): Observable<ApiResponse<StockLedgerReport>> {
    let params = new HttpParams()
      .set('warehouseId', warehouseId)
      .set('productId', productId);

    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);

    return this.http.get<ApiResponse<StockLedgerReport>>('/api/v1/inventory/ledger', { params });
  }

  // --- Point-in-time Reconciliation Report ---
  getReconciliationReport(
    warehouseId?: string,
    asOfDate?: string
  ): Observable<ApiResponse<StockReconciliationReport>> {
    let params = new HttpParams();
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (asOfDate) params = params.set('asOfDate', asOfDate);

    return this.http.get<ApiResponse<StockReconciliationReport>>('/api/v1/inventory/reconciliation', { params });
  }

  // --- Inter-Warehouse Transfers ---
  getTransfers(
    sourceWarehouseId?: string,
    destinationWarehouseId?: string,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<PagedResult<WarehouseTransfer>>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (sourceWarehouseId) params = params.set('sourceWarehouseId', sourceWarehouseId);
    if (destinationWarehouseId) params = params.set('destinationWarehouseId', destinationWarehouseId);

    return this.http.get<ApiResponse<PagedResult<WarehouseTransfer>>>('/api/v1/inventory/transfers', { params });
  }

  getTransferById(id: string): Observable<ApiResponse<WarehouseTransfer>> {
    return this.http.get<ApiResponse<WarehouseTransfer>>(`/api/v1/inventory/transfers/${id}`);
  }

  createTransfer(request: CreateWarehouseTransferRequest): Observable<ApiResponse<WarehouseTransfer>> {
    return this.http.post<ApiResponse<WarehouseTransfer>>('/api/v1/inventory/transfers', request);
  }

  // --- Stock Adjustments ---
  getAdjustments(
    warehouseId?: string,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<PagedResult<StockAdjustment>>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (warehouseId) params = params.set('warehouseId', warehouseId);

    return this.http.get<ApiResponse<PagedResult<StockAdjustment>>>('/api/v1/inventory/adjustments', { params });
  }

  getAdjustmentById(id: string): Observable<ApiResponse<StockAdjustment>> {
    return this.http.get<ApiResponse<StockAdjustment>>(`/api/v1/inventory/adjustments/${id}`);
  }

  createAdjustment(request: CreateStockAdjustmentRequest): Observable<ApiResponse<StockAdjustment>> {
    return this.http.post<ApiResponse<StockAdjustment>>('/api/v1/inventory/adjustments', request);
  }

  // --- Opening Balance ---
  recordOpeningBalance(request: RecordOpeningBalanceRequest): Observable<ApiResponse<StockMovement>> {
    return this.http.post<ApiResponse<StockMovement>>('/api/v1/inventory/opening-balance', request);
  }
}
