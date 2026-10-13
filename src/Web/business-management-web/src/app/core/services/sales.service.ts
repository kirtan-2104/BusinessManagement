import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  SalesOrder,
  CreateSalesOrderRequest,
  CustomerCreditStatus,
  DeliveryNote,
  CreateDeliveryNoteRequest,
  SalesInvoice,
  CreateSalesInvoiceRequest,
  CustomerReceipt,
  CreateCustomerReceiptRequest,
  SalesReturn,
  CreateSalesReturnRequest,
  SalesOrderStatus,
  DeliveryStatus,
  SalesInvoiceStatus,
  SalesReturnStatus
} from '../models/sales.models';

@Injectable({
  providedIn: 'root'
})
export class SalesService {
  private readonly http = inject(HttpClient);

  // --- Sales Orders ---
  getOrders(customerId?: string, status?: SalesOrderStatus): Observable<ApiResponse<SalesOrder[]>> {
    let params = new HttpParams();
    if (customerId) params = params.set('customerId', customerId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<SalesOrder[]>>('/api/v1/sales-orders', { params });
  }

  getOrderById(id: string): Observable<ApiResponse<SalesOrder>> {
    return this.http.get<ApiResponse<SalesOrder>>(`/api/v1/sales-orders/${id}`);
  }

  getCustomerCreditStatus(customerId: string): Observable<ApiResponse<CustomerCreditStatus>> {
    return this.http.get<ApiResponse<CustomerCreditStatus>>(`/api/v1/sales-orders/customer/${customerId}/credit-status`);
  }

  createOrder(request: CreateSalesOrderRequest): Observable<ApiResponse<SalesOrder>> {
    return this.http.post<ApiResponse<SalesOrder>>('/api/v1/sales-orders', request);
  }

  confirmOrder(id: string): Observable<ApiResponse<SalesOrder>> {
    return this.http.post<ApiResponse<SalesOrder>>(`/api/v1/sales-orders/${id}/confirm`, {});
  }

  cancelOrder(id: string, reason: string): Observable<ApiResponse<SalesOrder>> {
    return this.http.post<ApiResponse<SalesOrder>>(`/api/v1/sales-orders/${id}/cancel`, { reason });
  }

  // --- Delivery Notes (Challans) ---
  getDeliveries(customerId?: string, warehouseId?: string, status?: DeliveryStatus): Observable<ApiResponse<DeliveryNote[]>> {
    let params = new HttpParams();
    if (customerId) params = params.set('customerId', customerId);
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<DeliveryNote[]>>('/api/v1/deliveries', { params });
  }

  getDeliveryById(id: string): Observable<ApiResponse<DeliveryNote>> {
    return this.http.get<ApiResponse<DeliveryNote>>(`/api/v1/deliveries/${id}`);
  }

  createDelivery(request: CreateDeliveryNoteRequest): Observable<ApiResponse<DeliveryNote>> {
    return this.http.post<ApiResponse<DeliveryNote>>('/api/v1/deliveries', request);
  }

  dispatchDelivery(id: string): Observable<ApiResponse<DeliveryNote>> {
    return this.http.post<ApiResponse<DeliveryNote>>(`/api/v1/deliveries/${id}/dispatch`, {});
  }

  cancelDelivery(id: string): Observable<ApiResponse<DeliveryNote>> {
    return this.http.post<ApiResponse<DeliveryNote>>(`/api/v1/deliveries/${id}/cancel`, {});
  }

  // --- Sales Invoices ---
  getInvoices(customerId?: string, status?: SalesInvoiceStatus): Observable<ApiResponse<SalesInvoice[]>> {
    let params = new HttpParams();
    if (customerId) params = params.set('customerId', customerId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<SalesInvoice[]>>('/api/v1/sales-invoices', { params });
  }

  getInvoiceById(id: string): Observable<ApiResponse<SalesInvoice>> {
    return this.http.get<ApiResponse<SalesInvoice>>(`/api/v1/sales-invoices/${id}`);
  }

  createInvoice(request: CreateSalesInvoiceRequest): Observable<ApiResponse<SalesInvoice>> {
    return this.http.post<ApiResponse<SalesInvoice>>('/api/v1/sales-invoices', request);
  }

  postInvoice(id: string): Observable<ApiResponse<SalesInvoice>> {
    return this.http.post<ApiResponse<SalesInvoice>>(`/api/v1/sales-invoices/${id}/post`, {});
  }

  cancelInvoice(id: string, reason: string): Observable<ApiResponse<SalesInvoice>> {
    return this.http.post<ApiResponse<SalesInvoice>>(`/api/v1/sales-invoices/${id}/cancel`, { reason });
  }

  // --- Customer Receipts ---
  getReceipts(customerId?: string): Observable<ApiResponse<CustomerReceipt[]>> {
    let params = new HttpParams();
    if (customerId) params = params.set('customerId', customerId);

    return this.http.get<ApiResponse<CustomerReceipt[]>>('/api/v1/customer-receipts', { params });
  }

  getReceiptById(id: string): Observable<ApiResponse<CustomerReceipt>> {
    return this.http.get<ApiResponse<CustomerReceipt>>(`/api/v1/customer-receipts/${id}`);
  }

  createReceipt(request: CreateCustomerReceiptRequest): Observable<ApiResponse<CustomerReceipt>> {
    return this.http.post<ApiResponse<CustomerReceipt>>('/api/v1/customer-receipts', request);
  }

  reverseReceipt(id: string, reason: string): Observable<ApiResponse<CustomerReceipt>> {
    return this.http.post<ApiResponse<CustomerReceipt>>(`/api/v1/customer-receipts/${id}/reverse`, { reason });
  }

  // --- Sales Returns ---
  getReturns(customerId?: string, warehouseId?: string, status?: SalesReturnStatus): Observable<ApiResponse<SalesReturn[]>> {
    let params = new HttpParams();
    if (customerId) params = params.set('customerId', customerId);
    if (warehouseId) params = params.set('warehouseId', warehouseId);
    if (status) params = params.set('status', status.toString());

    return this.http.get<ApiResponse<SalesReturn[]>>('/api/v1/sales-returns', { params });
  }

  getReturnById(id: string): Observable<ApiResponse<SalesReturn>> {
    return this.http.get<ApiResponse<SalesReturn>>(`/api/v1/sales-returns/${id}`);
  }

  createReturn(request: CreateSalesReturnRequest): Observable<ApiResponse<SalesReturn>> {
    return this.http.post<ApiResponse<SalesReturn>>('/api/v1/sales-returns', request);
  }

  completeReturn(id: string): Observable<ApiResponse<SalesReturn>> {
    return this.http.post<ApiResponse<SalesReturn>>(`/api/v1/sales-returns/${id}/complete`, {});
  }

  cancelReturn(id: string): Observable<ApiResponse<SalesReturn>> {
    return this.http.post<ApiResponse<SalesReturn>>(`/api/v1/sales-returns/${id}/cancel`, {});
  }
}
