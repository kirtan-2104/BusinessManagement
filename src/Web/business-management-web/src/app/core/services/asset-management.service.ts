import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  AssetDto,
  RegisterAssetRequest,
  UpdateAssetLocationRequest,
  AssetStatus,
  AssetCategory,
  AssetCondition,
  RunDepreciationRequest,
  DepreciationLedgerDto,
  ScheduleMaintenanceRequest,
  CompleteMaintenanceRequest,
  MaintenanceDto,
  AddInsurancePolicyRequest,
  InsurancePolicyDto,
  InitiateDisposalRequest,
  DisposalDto,
  DisposalStatus
} from '../models/asset-management.models';

@Injectable({
  providedIn: 'root'
})
export class AssetManagementService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/assetmanagement';

  // --- Assets ---
  getAssets(status?: AssetStatus, category?: AssetCategory): Observable<ApiResponse<AssetDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    if (category !== undefined && category !== null) params = params.set('category', category.toString());
    return this.http.get<ApiResponse<AssetDto[]>>(`${this.baseUrl}/assets`, { params });
  }

  getAsset(id: string): Observable<ApiResponse<AssetDto>> {
    return this.http.get<ApiResponse<AssetDto>>(`${this.baseUrl}/assets/${id}`);
  }

  registerAsset(request: RegisterAssetRequest): Observable<ApiResponse<AssetDto>> {
    return this.http.post<ApiResponse<AssetDto>>(`${this.baseUrl}/assets`, request);
  }

  updateAssetLocation(id: string, request: UpdateAssetLocationRequest): Observable<ApiResponse<boolean>> {
    return this.http.put<ApiResponse<boolean>>(`${this.baseUrl}/assets/${id}/location`, request);
  }

  updateAssetCondition(id: string, condition: AssetCondition): Observable<ApiResponse<boolean>> {
    const params = new HttpParams().set('condition', condition.toString());
    return this.http.put<ApiResponse<boolean>>(`${this.baseUrl}/assets/${id}/condition`, {}, { params });
  }

  // --- Depreciation ---
  runDepreciation(request: RunDepreciationRequest): Observable<ApiResponse<DepreciationLedgerDto[]>> {
    return this.http.post<ApiResponse<DepreciationLedgerDto[]>>(`${this.baseUrl}/depreciation/run`, request);
  }

  getDepreciationLedger(assetId: string): Observable<ApiResponse<DepreciationLedgerDto[]>> {
    return this.http.get<ApiResponse<DepreciationLedgerDto[]>>(`${this.baseUrl}/assets/${assetId}/depreciation-ledger`);
  }

  // --- Maintenance ---
  getMaintenanceSchedules(assetId: string): Observable<ApiResponse<MaintenanceDto[]>> {
    return this.http.get<ApiResponse<MaintenanceDto[]>>(`${this.baseUrl}/assets/${assetId}/maintenance`);
  }

  getOverdueMaintenance(): Observable<ApiResponse<MaintenanceDto[]>> {
    return this.http.get<ApiResponse<MaintenanceDto[]>>(`${this.baseUrl}/maintenance/overdue`);
  }

  scheduleMaintenance(request: ScheduleMaintenanceRequest): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/maintenance`, request);
  }

  completeMaintenance(id: string, request: CompleteMaintenanceRequest): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/maintenance/${id}/complete`, request);
  }

  // --- Insurance ---
  getInsurancePolicies(assetId: string): Observable<ApiResponse<InsurancePolicyDto[]>> {
    return this.http.get<ApiResponse<InsurancePolicyDto[]>>(`${this.baseUrl}/assets/${assetId}/insurance`);
  }

  getExpiringPolicies(withinDays: number = 30): Observable<ApiResponse<InsurancePolicyDto[]>> {
    const params = new HttpParams().set('withinDays', withinDays.toString());
    return this.http.get<ApiResponse<InsurancePolicyDto[]>>(`${this.baseUrl}/insurance/expiring`, { params });
  }

  addInsurancePolicy(request: AddInsurancePolicyRequest): Observable<ApiResponse<string>> {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/insurance`, request);
  }

  // --- Disposal ---
  getDisposals(status?: DisposalStatus): Observable<ApiResponse<DisposalDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<DisposalDto[]>>(`${this.baseUrl}/disposals`, { params });
  }

  initiateDisposal(request: InitiateDisposalRequest): Observable<ApiResponse<DisposalDto>> {
    return this.http.post<ApiResponse<DisposalDto>>(`${this.baseUrl}/disposals`, request);
  }

  approveDisposal(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/disposals/${id}/approve`, {});
  }

  completeDisposal(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/disposals/${id}/complete`, {});
  }
}
