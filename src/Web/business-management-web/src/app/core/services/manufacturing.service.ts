import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  Bom,
  CreateBomRequest,
  ProductionOrder,
  CreateProductionOrderRequest,
  IssueMaterialsRequest,
  ProductionIssue,
  CompleteProductionRequest,
  ProductionReceipt,
  ProductionCostSheet,
  ProductionOrderStatus
} from '../models/manufacturing.models';

@Injectable({
  providedIn: 'root'
})
export class ManufacturingService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/manufacturing';

  // --- Bill of Materials ---
  getBoms(finishedGoodProductId?: string): Observable<ApiResponse<Bom[]>> {
    let params = new HttpParams();
    if (finishedGoodProductId) {
      params = params.set('finishedGoodProductId', finishedGoodProductId);
    }
    return this.http.get<ApiResponse<Bom[]>>(`${this.baseUrl}/boms`, { params });
  }

  getBom(id: string): Observable<ApiResponse<Bom>> {
    return this.http.get<ApiResponse<Bom>>(`${this.baseUrl}/boms/${id}`);
  }

  createBom(request: CreateBomRequest): Observable<ApiResponse<Bom>> {
    return this.http.post<ApiResponse<Bom>>(`${this.baseUrl}/boms`, request);
  }

  activateBom(id: string): Observable<ApiResponse<Bom>> {
    return this.http.post<ApiResponse<Bom>>(`${this.baseUrl}/boms/${id}/activate`, {});
  }

  deprecateBom(id: string): Observable<ApiResponse<Bom>> {
    return this.http.post<ApiResponse<Bom>>(`${this.baseUrl}/boms/${id}/deprecate`, {});
  }

  // --- Production Orders ---
  getOrders(status?: ProductionOrderStatus): Observable<ApiResponse<ProductionOrder[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) {
      params = params.set('status', status.toString());
    }
    return this.http.get<ApiResponse<ProductionOrder[]>>(`${this.baseUrl}/orders`, { params });
  }

  getOrder(id: string): Observable<ApiResponse<ProductionOrder>> {
    return this.http.get<ApiResponse<ProductionOrder>>(`${this.baseUrl}/orders/${id}`);
  }

  createOrder(request: CreateProductionOrderRequest): Observable<ApiResponse<ProductionOrder>> {
    return this.http.post<ApiResponse<ProductionOrder>>(`${this.baseUrl}/orders`, request);
  }

  releaseOrder(id: string): Observable<ApiResponse<ProductionOrder>> {
    return this.http.post<ApiResponse<ProductionOrder>>(`${this.baseUrl}/orders/${id}/release`, {});
  }

  issueMaterials(id: string, request: IssueMaterialsRequest): Observable<ApiResponse<ProductionIssue>> {
    return this.http.post<ApiResponse<ProductionIssue>>(`${this.baseUrl}/orders/${id}/issue-materials`, request);
  }

  completeOrder(id: string, request: CompleteProductionRequest): Observable<ApiResponse<ProductionReceipt>> {
    return this.http.post<ApiResponse<ProductionReceipt>>(`${this.baseUrl}/orders/${id}/complete`, request);
  }

  getCostSheet(id: string): Observable<ApiResponse<ProductionCostSheet>> {
    return this.http.get<ApiResponse<ProductionCostSheet>>(`${this.baseUrl}/orders/${id}/cost-sheet`);
  }
}
