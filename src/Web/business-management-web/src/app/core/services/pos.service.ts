import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  PosRegister,
  CreatePosRegisterRequest,
  PosShift,
  OpenShiftRequest,
  CloseShiftRequest,
  PosZReport,
  PosProductScan,
  PosPromotion,
  CreatePosPromotionRequest,
  CustomerLoyalty,
  EnrollLoyaltyRequest,
  CheckoutRequest,
  PosTransaction
} from '../models/pos.models';

@Injectable({
  providedIn: 'root'
})
export class PosService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/pos';

  getRegisters(branchId?: string): Observable<ApiResponse<PosRegister[]>> {
    let params = new HttpParams();
    if (branchId) params = params.set('branchId', branchId);
    return this.http.get<ApiResponse<PosRegister[]>>(`${this.baseUrl}/registers`, { params });
  }

  createRegister(request: CreatePosRegisterRequest): Observable<ApiResponse<PosRegister>> {
    return this.http.post<ApiResponse<PosRegister>>(`${this.baseUrl}/registers`, request);
  }

  openShift(request: OpenShiftRequest): Observable<ApiResponse<PosShift>> {
    return this.http.post<ApiResponse<PosShift>>(`${this.baseUrl}/shifts/open`, request);
  }

  closeShift(request: CloseShiftRequest): Observable<ApiResponse<PosShift>> {
    return this.http.post<ApiResponse<PosShift>>(`${this.baseUrl}/shifts/close`, request);
  }

  getCurrentShift(registerId: string): Observable<ApiResponse<PosShift | null>> {
    return this.http.get<ApiResponse<PosShift | null>>(`${this.baseUrl}/shifts/current/${registerId}`);
  }

  getRecentShifts(registerId?: string, limit: number = 20): Observable<ApiResponse<PosShift[]>> {
    let params = new HttpParams().set('limit', limit.toString());
    if (registerId) params = params.set('registerId', registerId);
    return this.http.get<ApiResponse<PosShift[]>>(`${this.baseUrl}/shifts/recent`, { params });
  }

  getZReport(shiftId: string): Observable<ApiResponse<PosZReport>> {
    return this.http.get<ApiResponse<PosZReport>>(`${this.baseUrl}/shifts/${shiftId}/z-report`);
  }

  scanProduct(barcodeOrCode: string, warehouseId: string): Observable<ApiResponse<PosProductScan | null>> {
    const params = new HttpParams()
      .set('barcodeOrCode', barcodeOrCode)
      .set('warehouseId', warehouseId);
    return this.http.get<ApiResponse<PosProductScan | null>>(`${this.baseUrl}/products/scan`, { params });
  }

  searchProducts(query: string, warehouseId: string, limit: number = 20): Observable<ApiResponse<PosProductScan[]>> {
    let params = new HttpParams()
      .set('warehouseId', warehouseId)
      .set('limit', limit.toString());
    if (query) params = params.set('query', query);
    return this.http.get<ApiResponse<PosProductScan[]>>(`${this.baseUrl}/products/search`, { params });
  }

  getPromotions(): Observable<ApiResponse<PosPromotion[]>> {
    return this.http.get<ApiResponse<PosPromotion[]>>(`${this.baseUrl}/promotions`);
  }

  createPromotion(request: CreatePosPromotionRequest): Observable<ApiResponse<PosPromotion>> {
    return this.http.post<ApiResponse<PosPromotion>>(`${this.baseUrl}/promotions`, request);
  }

  getLoyalty(query: string): Observable<ApiResponse<CustomerLoyalty | null>> {
    const params = new HttpParams().set('query', query);
    return this.http.get<ApiResponse<CustomerLoyalty | null>>(`${this.baseUrl}/loyalty`, { params });
  }

  enrollLoyalty(request: EnrollLoyaltyRequest): Observable<ApiResponse<CustomerLoyalty>> {
    return this.http.post<ApiResponse<CustomerLoyalty>>(`${this.baseUrl}/loyalty/enroll`, request);
  }

  checkout(request: CheckoutRequest): Observable<ApiResponse<PosTransaction>> {
    return this.http.post<ApiResponse<PosTransaction>>(`${this.baseUrl}/checkout`, request);
  }

  getTransaction(id: string): Observable<ApiResponse<PosTransaction | null>> {
    return this.http.get<ApiResponse<PosTransaction | null>>(`${this.baseUrl}/transactions/${id}`);
  }

  getTransactionByReceipt(receiptNumber: string): Observable<ApiResponse<PosTransaction | null>> {
    return this.http.get<ApiResponse<PosTransaction | null>>(`${this.baseUrl}/transactions/receipt/${receiptNumber}`);
  }

  getShiftTransactions(shiftId: string): Observable<ApiResponse<PosTransaction[]>> {
    return this.http.get<ApiResponse<PosTransaction[]>>(`${this.baseUrl}/shifts/${shiftId}/transactions`);
  }

  voidTransaction(id: string, reason: string): Observable<ApiResponse<PosTransaction>> {
    return this.http.post<ApiResponse<PosTransaction>>(`${this.baseUrl}/transactions/${id}/void`, { reason });
  }
}
