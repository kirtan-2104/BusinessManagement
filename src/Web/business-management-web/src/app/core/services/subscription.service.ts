import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ApiResponse<T> {
  success: boolean;
  data: T;
  errors: { code: string; message: string; field?: string }[];
  meta?: { page: number; pageSize: number; totalCount: number; totalPages: number };
}

export type PlanTier = 'Starter' | 'Professional' | 'Enterprise';
export type SubscriptionStatus = 'Trial' | 'Active' | 'PastDue' | 'Cancelled' | 'Suspended' | 'Expired';
export type BillingCycle = 'Monthly' | 'Annual';
export type InvoiceStatus = 'Pending' | 'Paid' | 'Failed' | 'Void';

export interface SubscriptionPlanDto {
  id: string;
  code: string;
  name: string;
  tier: PlanTier;
  description: string;
  monthlyPrice: number;
  annualPrice: number;
  currency: string;
  maxUsers: number;
  maxBranches: number;
  maxWarehouses: number;
  maxMonthlyTransactions: number;
  storageGb: number;
  allowedModules: string[];
  isActive: boolean;
  isPublic: boolean;
}

export interface CreateSubscriptionPlanRequest {
  code: string;
  name: string;
  tier: PlanTier;
  description: string;
  monthlyPrice: number;
  annualPrice: number;
  maxUsers: number;
  maxBranches: number;
  maxWarehouses: number;
  maxMonthlyTransactions: number;
  storageGb: number;
  allowedModules: string[];
  currency?: string;
  isPublic?: boolean;
}

export interface UpdateSubscriptionPlanRequest {
  name: string;
  description: string;
  monthlyPrice: number;
  annualPrice: number;
  maxUsers: number;
  maxBranches: number;
  maxWarehouses: number;
  maxMonthlyTransactions: number;
  storageGb: number;
  allowedModules: string[];
  isActive: boolean;
  isPublic: boolean;
}

export interface TenantSubscriptionDto {
  id: string;
  tenantId: string;
  planId: string;
  planCode: string;
  planName: string;
  planTier: PlanTier;
  status: SubscriptionStatus;
  billingCycle: BillingCycle;
  startDate: string;
  currentPeriodStart: string;
  currentPeriodEnd: string;
  trialEndsAt?: string;
  autoRenew: boolean;
  isTrialExpired: boolean;
  daysRemaining: number;
}

export interface ChangeSubscriptionRequest {
  newPlanId: string;
  billingCycle: BillingCycle;
}

export interface SubscriptionInvoiceDto {
  id: string;
  tenantId: string;
  subscriptionId: string;
  invoiceNumber: string;
  amount: number;
  currency: string;
  status: InvoiceStatus;
  periodStart: string;
  periodEnd: string;
  paidAt?: string;
  paymentGateway: string;
  paymentReference?: string;
}

export interface EntitlementStatusDto {
  tenantId: string;
  planCode: string;
  planName: string;
  isActive: boolean;
  currentUsers: number;
  maxUsers: number;
  hasUserLimitReached: boolean;
  currentBranches: number;
  maxBranches: number;
  hasBranchLimitReached: boolean;
  currentWarehouses: number;
  maxWarehouses: number;
  hasWarehouseLimitReached: boolean;
  allowedModules: string[];
}

export interface PlatformOverviewDto {
  totalTenants: number;
  activeTenants: number;
  trialTenants: number;
  suspendedTenants: number;
  monthlyRecurringRevenue: number;
  annualRecurringRevenue: number;
  planDistribution: Record<string, number>;
}

export interface PlatformTenantSummaryDto {
  tenantId: string;
  code: string;
  name: string;
  businessType: number;
  currency: string;
  isActive: boolean;
  createdAt: string;
  planCode?: string;
  planName?: string;
  subscriptionStatus?: SubscriptionStatus;
  periodEnd?: string;
}

export interface ProvisionTenantRequest {
  code: string;
  name: string;
  businessType: number;
  currency: string;
  planId: string;
  billingCycle: BillingCycle;
  adminEmail: string;
  adminFullName: string;
  adminPassword: string;
}

@Injectable({
  providedIn: 'root'
})
export class SubscriptionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  // Tenant Subscription & Plans
  getPlans(): Observable<ApiResponse<SubscriptionPlanDto[]>> {
    return this.http.get<ApiResponse<SubscriptionPlanDto[]>>(`${this.baseUrl}/subscriptions/plans`);
  }

  getCurrentSubscription(): Observable<ApiResponse<TenantSubscriptionDto>> {
    return this.http.get<ApiResponse<TenantSubscriptionDto>>(`${this.baseUrl}/subscriptions/current`);
  }

  changeSubscription(req: ChangeSubscriptionRequest): Observable<ApiResponse<TenantSubscriptionDto>> {
    return this.http.post<ApiResponse<TenantSubscriptionDto>>(`${this.baseUrl}/subscriptions/change`, req);
  }

  cancelSubscription(): Observable<ApiResponse<TenantSubscriptionDto>> {
    return this.http.post<ApiResponse<TenantSubscriptionDto>>(`${this.baseUrl}/subscriptions/cancel`, {});
  }

  getEntitlements(): Observable<ApiResponse<EntitlementStatusDto>> {
    return this.http.get<ApiResponse<EntitlementStatusDto>>(`${this.baseUrl}/subscriptions/entitlements`);
  }

  getInvoices(): Observable<ApiResponse<SubscriptionInvoiceDto[]>> {
    return this.http.get<ApiResponse<SubscriptionInvoiceDto[]>>(`${this.baseUrl}/subscriptions/invoices`);
  }

  payInvoice(id: string): Observable<ApiResponse<SubscriptionInvoiceDto>> {
    return this.http.post<ApiResponse<SubscriptionInvoiceDto>>(`${this.baseUrl}/subscriptions/invoices/${id}/pay`, {});
  }

  // Platform Admin
  getPlatformOverview(): Observable<ApiResponse<PlatformOverviewDto>> {
    return this.http.get<ApiResponse<PlatformOverviewDto>>(`${this.baseUrl}/platform-admin/overview`);
  }

  getPlatformTenants(search?: string, status?: string): Observable<ApiResponse<PlatformTenantSummaryDto[]>> {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    if (status) params = params.set('status', status);
    return this.http.get<ApiResponse<PlatformTenantSummaryDto[]>>(`${this.baseUrl}/platform-admin/tenants`, { params });
  }

  provisionTenant(req: ProvisionTenantRequest): Observable<ApiResponse<PlatformTenantSummaryDto>> {
    return this.http.post<ApiResponse<PlatformTenantSummaryDto>>(`${this.baseUrl}/platform-admin/tenants/provision`, req);
  }

  suspendTenant(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/platform-admin/tenants/${id}/suspend`, {});
  }

  reactivateTenant(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/platform-admin/tenants/${id}/reactivate`, {});
  }

  createPlan(req: CreateSubscriptionPlanRequest): Observable<ApiResponse<SubscriptionPlanDto>> {
    return this.http.post<ApiResponse<SubscriptionPlanDto>>(`${this.baseUrl}/platform-admin/plans`, req);
  }

  updatePlan(id: string, req: UpdateSubscriptionPlanRequest): Observable<ApiResponse<SubscriptionPlanDto>> {
    return this.http.put<ApiResponse<SubscriptionPlanDto>>(`${this.baseUrl}/platform-admin/plans/${id}`, req);
  }
}
