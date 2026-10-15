import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  PropertyDto,
  PropertyUnitDto,
  CreatePropertyRequest,
  CreatePropertyUnitRequest,
  UpdatePropertyRequest,
  UpdatePropertyUnitRequest,
  LeaseAgreementDto,
  CreateLeaseRequest,
  TerminateLeaseRequest,
  GenerateRentRollRequest,
  RentRollGenerationResultDto,
  MaintenanceRequestDto,
  CreateMaintenanceRequest,
  UpdateMaintenanceStatusRequest,
  UtilityMeterReadingDto,
  LogUtilityReadingRequest,
  PropertyType,
  LeaseStatus,
  MaintenanceStatus
} from '../models/realestate.models';

@Injectable({
  providedIn: 'root'
})
export class RealEstateService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/realestate';

  // --- Properties & Units ---
  getProperties(type?: PropertyType): Observable<ApiResponse<PropertyDto[]>> {
    let params = new HttpParams();
    if (type !== undefined && type !== null) {
      params = params.set('type', type.toString());
    }
    return this.http.get<ApiResponse<PropertyDto[]>>(`${this.baseUrl}/properties`, { params });
  }

  getProperty(id: string): Observable<ApiResponse<PropertyDto>> {
    return this.http.get<ApiResponse<PropertyDto>>(`${this.baseUrl}/properties/${id}`);
  }

  createProperty(request: CreatePropertyRequest): Observable<ApiResponse<PropertyDto>> {
    return this.http.post<ApiResponse<PropertyDto>>(`${this.baseUrl}/properties`, request);
  }

  updateProperty(id: string, request: UpdatePropertyRequest): Observable<ApiResponse<PropertyDto>> {
    return this.http.put<ApiResponse<PropertyDto>>(`${this.baseUrl}/properties/${id}`, request);
  }

  addUnit(propertyId: string, request: CreatePropertyUnitRequest): Observable<ApiResponse<PropertyUnitDto>> {
    return this.http.post<ApiResponse<PropertyUnitDto>>(`${this.baseUrl}/properties/${propertyId}/units`, request);
  }

  updateUnit(propertyId: string, unitId: string, request: UpdatePropertyUnitRequest): Observable<ApiResponse<PropertyUnitDto>> {
    return this.http.put<ApiResponse<PropertyUnitDto>>(`${this.baseUrl}/properties/${propertyId}/units/${unitId}`, request);
  }

  deleteUnit(propertyId: string, unitId: string): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/properties/${propertyId}/units/${unitId}`);
  }

  // --- Leases & Rent Roll ---
  getLeases(propertyId?: string, tenantPartyId?: string, status?: LeaseStatus): Observable<ApiResponse<LeaseAgreementDto[]>> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    if (tenantPartyId) params = params.set('tenantPartyId', tenantPartyId);
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<LeaseAgreementDto[]>>(`${this.baseUrl}/leases`, { params });
  }

  getLease(id: string): Observable<ApiResponse<LeaseAgreementDto>> {
    return this.http.get<ApiResponse<LeaseAgreementDto>>(`${this.baseUrl}/leases/${id}`);
  }

  createLease(request: CreateLeaseRequest): Observable<ApiResponse<LeaseAgreementDto>> {
    return this.http.post<ApiResponse<LeaseAgreementDto>>(`${this.baseUrl}/leases`, request);
  }

  terminateLease(id: string, request: TerminateLeaseRequest): Observable<ApiResponse<LeaseAgreementDto>> {
    return this.http.post<ApiResponse<LeaseAgreementDto>>(`${this.baseUrl}/leases/${id}/terminate`, request);
  }

  generateRentRoll(request: GenerateRentRollRequest): Observable<ApiResponse<RentRollGenerationResultDto>> {
    return this.http.post<ApiResponse<RentRollGenerationResultDto>>(`${this.baseUrl}/rent-roll/generate`, request);
  }

  // --- Maintenance Work Orders ---
  getMaintenanceRequests(propertyId?: string, status?: MaintenanceStatus): Observable<ApiResponse<MaintenanceRequestDto[]>> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<MaintenanceRequestDto[]>>(`${this.baseUrl}/maintenance`, { params });
  }

  getMaintenanceRequest(id: string): Observable<ApiResponse<MaintenanceRequestDto>> {
    return this.http.get<ApiResponse<MaintenanceRequestDto>>(`${this.baseUrl}/maintenance/${id}`);
  }

  createMaintenanceRequest(request: CreateMaintenanceRequest): Observable<ApiResponse<MaintenanceRequestDto>> {
    return this.http.post<ApiResponse<MaintenanceRequestDto>>(`${this.baseUrl}/maintenance`, request);
  }

  updateMaintenanceStatus(id: string, request: UpdateMaintenanceStatusRequest): Observable<ApiResponse<MaintenanceRequestDto>> {
    return this.http.post<ApiResponse<MaintenanceRequestDto>>(`${this.baseUrl}/maintenance/${id}/status`, request);
  }

  // --- Utility Meter Readings ---
  getUtilityReadings(propertyId?: string, unitId?: string): Observable<ApiResponse<UtilityMeterReadingDto[]>> {
    let params = new HttpParams();
    if (propertyId) params = params.set('propertyId', propertyId);
    if (unitId) params = params.set('unitId', unitId);
    return this.http.get<ApiResponse<UtilityMeterReadingDto[]>>(`${this.baseUrl}/utilities`, { params });
  }

  logUtilityReading(request: LogUtilityReadingRequest): Observable<ApiResponse<UtilityMeterReadingDto>> {
    return this.http.post<ApiResponse<UtilityMeterReadingDto>>(`${this.baseUrl}/utilities`, request);
  }
}
