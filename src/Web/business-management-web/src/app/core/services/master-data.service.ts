import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  Product,
  CreateProductRequest,
  UpdateProductRequest,
  UpdatePricingRequest,
  UnitConversionResult,
  Category,
  CategoryTree,
  CreateCategoryRequest,
  UpdateCategoryRequest,
  UnitOfMeasure,
  CreateUnitRequest,
  UpdateUnitRequest,
  Party,
  PartyDetail,
  PartyType,
  CreatePartyRequest,
  UpdatePartyRequest,
  Branch,
  CreateBranchRequest,
  Warehouse,
  CreateWarehouseRequest
} from '../models/master-data.models';

@Injectable({
  providedIn: 'root'
})
export class MasterDataService {
  private readonly http = inject(HttpClient);

  // Products
  getProducts(
    search?: string,
    categoryId?: string,
    baseUnit?: string,
    isActive?: boolean,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<Product[]>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (search) params = params.set('search', search);
    if (categoryId) params = params.set('categoryId', categoryId);
    if (baseUnit) params = params.set('baseUnit', baseUnit);
    if (isActive !== undefined && isActive !== null) params = params.set('isActive', isActive.toString());

    return this.http.get<ApiResponse<Product[]>>('/api/v1/products', { params });
  }

  getProductById(id: string): Observable<ApiResponse<Product>> {
    return this.http.get<ApiResponse<Product>>(`/api/v1/products/${id}`);
  }

  createProduct(request: CreateProductRequest): Observable<ApiResponse<Product>> {
    return this.http.post<ApiResponse<Product>>('/api/v1/products', request);
  }

  updateProduct(id: string, request: UpdateProductRequest): Observable<ApiResponse<Product>> {
    return this.http.put<ApiResponse<Product>>(`/api/v1/products/${id}`, request);
  }

  updateProductPricing(id: string, request: UpdatePricingRequest): Observable<ApiResponse<Product>> {
    return this.http.put<ApiResponse<Product>>(`/api/v1/products/${id}/pricing`, request);
  }

  calculateUnitConversion(id: string, quantity: number, fromUnitCode: string): Observable<ApiResponse<UnitConversionResult>> {
    return this.http.post<ApiResponse<UnitConversionResult>>(`/api/v1/products/${id}/calculate-conversion`, {
      quantity,
      fromUnitCode
    });
  }

  toggleProductStatus(id: string, active: boolean): Observable<ApiResponse<void>> {
    return this.http.patch<ApiResponse<void>>(`/api/v1/products/${id}/status?active=${active}`, {});
  }

  // Categories
  getCategoriesTree(): Observable<ApiResponse<CategoryTree[]>> {
    return this.http.get<ApiResponse<CategoryTree[]>>('/api/v1/categories/tree');
  }

  getCategories(page: number = 1, pageSize: number = 50): Observable<ApiResponse<Category[]>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<ApiResponse<Category[]>>('/api/v1/categories', { params });
  }

  createCategory(request: CreateCategoryRequest): Observable<ApiResponse<Category>> {
    return this.http.post<ApiResponse<Category>>('/api/v1/categories', request);
  }

  updateCategory(id: string, request: UpdateCategoryRequest): Observable<ApiResponse<Category>> {
    return this.http.put<ApiResponse<Category>>(`/api/v1/categories/${id}`, request);
  }

  toggleCategoryStatus(id: string, active: boolean): Observable<ApiResponse<void>> {
    return this.http.patch<ApiResponse<void>>(`/api/v1/categories/${id}/status?active=${active}`, {});
  }

  // Units of Measure
  getUnits(activeOnly?: boolean): Observable<ApiResponse<UnitOfMeasure[]>> {
    let params = new HttpParams();
    if (activeOnly !== undefined) params = params.set('activeOnly', activeOnly.toString());
    return this.http.get<ApiResponse<UnitOfMeasure[]>>('/api/v1/units', { params });
  }

  createUnit(request: CreateUnitRequest): Observable<ApiResponse<UnitOfMeasure>> {
    return this.http.post<ApiResponse<UnitOfMeasure>>('/api/v1/units', request);
  }

  updateUnit(id: string, request: UpdateUnitRequest): Observable<ApiResponse<UnitOfMeasure>> {
    return this.http.put<ApiResponse<UnitOfMeasure>>(`/api/v1/units/${id}`, request);
  }

  toggleUnitStatus(id: string, active: boolean): Observable<ApiResponse<void>> {
    return this.http.patch<ApiResponse<void>>(`/api/v1/units/${id}/status?active=${active}`, {});
  }

  // Parties (Customers & Suppliers)
  getParties(
    search?: string,
    partyType?: PartyType,
    stateCode?: string,
    isActive?: boolean,
    page: number = 1,
    pageSize: number = 20
  ): Observable<ApiResponse<Party[]>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (search) params = params.set('search', search);
    if (partyType !== undefined && partyType !== null) params = params.set('partyType', partyType.toString());
    if (stateCode) params = params.set('stateCode', stateCode);
    if (isActive !== undefined && isActive !== null) params = params.set('isActive', isActive.toString());

    return this.http.get<ApiResponse<Party[]>>('/api/v1/parties', { params });
  }

  getPartyById(id: string): Observable<ApiResponse<PartyDetail>> {
    return this.http.get<ApiResponse<PartyDetail>>(`/api/v1/parties/${id}`);
  }

  createParty(request: CreatePartyRequest): Observable<ApiResponse<PartyDetail>> {
    return this.http.post<ApiResponse<PartyDetail>>('/api/v1/parties', request);
  }

  updateParty(id: string, request: UpdatePartyRequest): Observable<ApiResponse<PartyDetail>> {
    return this.http.put<ApiResponse<PartyDetail>>(`/api/v1/parties/${id}`, request);
  }

  updateCreditTerms(id: string, creditLimit: number, creditDays: number, currencyCode?: string): Observable<ApiResponse<PartyDetail>> {
    return this.http.put<ApiResponse<PartyDetail>>(`/api/v1/parties/${id}/credit-terms`, {
      creditLimit,
      creditDays,
      currencyCode
    });
  }

  togglePartyStatus(id: string, active: boolean): Observable<ApiResponse<void>> {
    return this.http.patch<ApiResponse<void>>(`/api/v1/parties/${id}/status?active=${active}`, {});
  }

  // Branches & Warehouses
  getBranches(activeOnly?: boolean): Observable<ApiResponse<Branch[]>> {
    let params = new HttpParams();
    if (activeOnly !== undefined) params = params.set('activeOnly', activeOnly.toString());
    return this.http.get<ApiResponse<Branch[]>>('/api/v1/branches', { params });
  }

  createBranch(request: CreateBranchRequest): Observable<ApiResponse<Branch>> {
    return this.http.post<ApiResponse<Branch>>('/api/v1/branches', request);
  }

  getWarehouses(branchId?: string, activeOnly?: boolean): Observable<ApiResponse<Warehouse[]>> {
    let params = new HttpParams();
    if (branchId) params = params.set('branchId', branchId);
    if (activeOnly !== undefined) params = params.set('activeOnly', activeOnly.toString());
    return this.http.get<ApiResponse<Warehouse[]>>('/api/v1/warehouses', { params });
  }

  createWarehouse(request: CreateWarehouseRequest): Observable<ApiResponse<Warehouse>> {
    return this.http.post<ApiResponse<Warehouse>>('/api/v1/warehouses', request);
  }
}
