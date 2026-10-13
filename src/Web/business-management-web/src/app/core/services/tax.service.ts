import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  TenantTaxConfiguration,
  UpdateTaxConfigurationRequest,
  TaxRate,
  CreateTaxRateRequest,
  UpdateTaxRateRequest,
  HsnSacCode,
  CreateHsnSacRequest,
  UpdateHsnSacRequest,
  TaxExemptionReason,
  TaxCalculationDetail,
  SimulateTaxRequest,
  TaxRegime,
  HsnSacType
} from '../models/tax.models';

@Injectable({
  providedIn: 'root'
})
export class TaxService {
  private readonly http = inject(HttpClient);

  // --- Configuration ---
  getConfiguration(): Observable<ApiResponse<TenantTaxConfiguration>> {
    return this.http.get<ApiResponse<TenantTaxConfiguration>>('/api/v1/tax/configuration');
  }

  updateConfiguration(request: UpdateTaxConfigurationRequest): Observable<ApiResponse<TenantTaxConfiguration>> {
    return this.http.put<ApiResponse<TenantTaxConfiguration>>('/api/v1/tax/configuration', request);
  }

  validateGstin(gstin: string): Observable<ApiResponse<boolean>> {
    const params = new HttpParams().set('gstin', gstin);
    return this.http.get<ApiResponse<boolean>>('/api/v1/tax/configuration/validate-gstin', { params });
  }

  // --- Tax Rates ---
  getTaxRates(regime?: TaxRegime, activeOnly: boolean = false): Observable<ApiResponse<TaxRate[]>> {
    let params = new HttpParams();
    if (regime !== undefined && regime !== null) {
      params = params.set('regime', regime.toString());
    }
    if (activeOnly) {
      params = params.set('activeOnly', 'true');
    }
    return this.http.get<ApiResponse<TaxRate[]>>('/api/v1/tax/rates', { params });
  }

  getTaxRateById(id: string): Observable<ApiResponse<TaxRate>> {
    return this.http.get<ApiResponse<TaxRate>>(`/api/v1/tax/rates/${id}`);
  }

  getEffectiveTaxRate(code: string, date?: string): Observable<ApiResponse<TaxRate>> {
    let params = new HttpParams().set('code', code);
    if (date) {
      params = params.set('date', date);
    }
    return this.http.get<ApiResponse<TaxRate>>('/api/v1/tax/rates/effective', { params });
  }

  createTaxRate(request: CreateTaxRateRequest): Observable<ApiResponse<TaxRate>> {
    return this.http.post<ApiResponse<TaxRate>>('/api/v1/tax/rates', request);
  }

  updateTaxRate(id: string, request: UpdateTaxRateRequest): Observable<ApiResponse<TaxRate>> {
    return this.http.put<ApiResponse<TaxRate>>(`/api/v1/tax/rates/${id}`, request);
  }

  seedStandardRates(): Observable<ApiResponse<number>> {
    return this.http.post<ApiResponse<number>>('/api/v1/tax/rates/seed', {});
  }

  // --- HSN / SAC Codes ---
  getHsnSacCodes(
    search?: string,
    type?: HsnSacType,
    chapter?: string,
    activeOnly: boolean = false
  ): Observable<ApiResponse<HsnSacCode[]>> {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    if (type !== undefined && type !== null) params = params.set('type', type.toString());
    if (chapter) params = params.set('chapter', chapter);
    if (activeOnly) params = params.set('activeOnly', 'true');

    return this.http.get<ApiResponse<HsnSacCode[]>>('/api/v1/tax/hsn-sac', { params });
  }

  getHsnSacByCode(code: string): Observable<ApiResponse<HsnSacCode>> {
    return this.http.get<ApiResponse<HsnSacCode>>(`/api/v1/tax/hsn-sac/${code}`);
  }

  createHsnSac(request: CreateHsnSacRequest): Observable<ApiResponse<HsnSacCode>> {
    return this.http.post<ApiResponse<HsnSacCode>>('/api/v1/tax/hsn-sac', request);
  }

  updateHsnSac(id: string, request: UpdateHsnSacRequest): Observable<ApiResponse<HsnSacCode>> {
    return this.http.put<ApiResponse<HsnSacCode>>(`/api/v1/tax/hsn-sac/${id}`, request);
  }

  seedPlasticsHsnCatalog(): Observable<ApiResponse<number>> {
    return this.http.post<ApiResponse<number>>('/api/v1/tax/hsn-sac/seed-plastics', {});
  }

  // --- Exemptions ---
  getExemptionReasons(): Observable<ApiResponse<TaxExemptionReason[]>> {
    return this.http.get<ApiResponse<TaxExemptionReason[]>>('/api/v1/tax/exemptions');
  }

  // --- Simulation ---
  simulateTax(request: SimulateTaxRequest): Observable<ApiResponse<TaxCalculationDetail>> {
    return this.http.post<ApiResponse<TaxCalculationDetail>>('/api/v1/tax/calculate/simulate', request);
  }
}
