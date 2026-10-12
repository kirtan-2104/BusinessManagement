import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  PurchaseOrder,
  CreatePurchaseOrderRequest,
  GoodsReceipt,
  CreateGoodsReceiptRequest,
  InspectGoodsReceiptRequest,
  PurchaseBill,
  CreatePurchaseBillRequest,
  SupplierPayment,
  CreateSupplierPaymentRequest,
  PurchaseOrderStatus,
  GoodsReceiptStatus,
  PurchaseBillStatus
} from '../models/procurement.models';

@Injectable({
  providedIn: 'root'
})
export class ProcurementService {
  private readonly http = inject(HttpClient);

  // --- Purchase Orders ---
  getOrders(
    supplierId?: string,
    status?: PurchaseOrderStatus,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<PurchaseOrder[]>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (supplierId) params = params.set('supplierId', supplierId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<PurchaseOrder[]>>('/api/v1/purchase-orders', { params });
  }

  getOrderById(id: string): Observable<ApiResponse<PurchaseOrder>> {
    return this.http.get<ApiResponse<PurchaseOrder>>(`/api/v1/purchase-orders/${id}`);
  }

  createOrder(request: CreatePurchaseOrderRequest): Observable<ApiResponse<PurchaseOrder>> {
    return this.http.post<ApiResponse<PurchaseOrder>>('/api/v1/purchase-orders', request);
  }

  submitOrder(id: string): Observable<ApiResponse<PurchaseOrder>> {
    return this.http.post<ApiResponse<PurchaseOrder>>(`/api/v1/purchase-orders/${id}/submit`, {});
  }

  approveOrder(id: string): Observable<ApiResponse<PurchaseOrder>> {
    return this.http.post<ApiResponse<PurchaseOrder>>(`/api/v1/purchase-orders/${id}/approve`, {});
  }

  cancelOrder(id: string, reason: string): Observable<ApiResponse<PurchaseOrder>> {
    return this.http.post<ApiResponse<PurchaseOrder>>(`/api/v1/purchase-orders/${id}/cancel`, { reason });
  }

  // --- Goods Receipts ---
  getReceipts(
    supplierId?: string,
    warehouseId?: string,
    status?: GoodsReceiptStatus,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<GoodsReceipt[]>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (supplierId) params = params.set('supplierId', supplierId);
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<GoodsReceipt[]>>('/api/v1/goods-receipts', { params });
  }

  getReceiptById(id: string): Observable<ApiResponse<GoodsReceipt>> {
    return this.http.get<ApiResponse<GoodsReceipt>>(`/api/v1/goods-receipts/${id}`);
  }

  createReceipt(request: CreateGoodsReceiptRequest): Observable<ApiResponse<GoodsReceipt>> {
    return this.http.post<ApiResponse<GoodsReceipt>>('/api/v1/goods-receipts', request);
  }

  inspectReceipt(id: string, request: InspectGoodsReceiptRequest): Observable<ApiResponse<GoodsReceipt>> {
    return this.http.post<ApiResponse<GoodsReceipt>>(`/api/v1/goods-receipts/${id}/inspect`, request);
  }

  postReceipt(id: string): Observable<ApiResponse<GoodsReceipt>> {
    return this.http.post<ApiResponse<GoodsReceipt>>(`/api/v1/goods-receipts/${id}/post`, {});
  }

  cancelReceipt(id: string): Observable<ApiResponse<GoodsReceipt>> {
    return this.http.post<ApiResponse<GoodsReceipt>>(`/api/v1/goods-receipts/${id}/cancel`, {});
  }

  // --- Purchase Bills ---
  getBills(
    supplierId?: string,
    status?: PurchaseBillStatus,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<PurchaseBill[]>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (supplierId) params = params.set('supplierId', supplierId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<PurchaseBill[]>>('/api/v1/purchase-bills', { params });
  }

  getBillById(id: string): Observable<ApiResponse<PurchaseBill>> {
    return this.http.get<ApiResponse<PurchaseBill>>(`/api/v1/purchase-bills/${id}`);
  }

  createBill(request: CreatePurchaseBillRequest): Observable<ApiResponse<PurchaseBill>> {
    return this.http.post<ApiResponse<PurchaseBill>>('/api/v1/purchase-bills', request);
  }

  postBill(id: string): Observable<ApiResponse<PurchaseBill>> {
    return this.http.post<ApiResponse<PurchaseBill>>(`/api/v1/purchase-bills/${id}/post`, {});
  }

  cancelBill(id: string): Observable<ApiResponse<PurchaseBill>> {
    return this.http.post<ApiResponse<PurchaseBill>>(`/api/v1/purchase-bills/${id}/cancel`, {});
  }

  // --- Supplier Payments ---
  getPayments(
    supplierId?: string,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<SupplierPayment[]>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (supplierId) params = params.set('supplierId', supplierId);

    return this.http.get<ApiResponse<SupplierPayment[]>>('/api/v1/supplier-payments', { params });
  }

  getPaymentById(id: string): Observable<ApiResponse<SupplierPayment>> {
    return this.http.get<ApiResponse<SupplierPayment>>(`/api/v1/supplier-payments/${id}`);
  }

  createPayment(request: CreateSupplierPaymentRequest): Observable<ApiResponse<SupplierPayment>> {
    return this.http.post<ApiResponse<SupplierPayment>>('/api/v1/supplier-payments', request);
  }
}
