import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  SubscriptionService,
  PlatformOverviewDto,
  PlatformTenantSummaryDto,
  SubscriptionPlanDto,
  PlanTier,
  BillingCycle,
  SubscriptionStatus
} from '../../core/services/subscription.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-platform-admin',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="platform-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Platform Super-Admin Portal</h1>
          <p class="page-subtitle">Multi-tenant fleet management, subscriber health, recurring revenue analytics, and tier catalog.</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-outline" (click)="openPlanModal()">
            <span>➕ New Plan</span>
          </button>
          <button class="btn btn-primary" (click)="openProvisionModal()">
            <span>🚀 Provision Tenant</span>
          </button>
        </div>
      </div>

      <!-- KPI METRICS GRID -->
      <div class="metrics-grid">
        <div class="metric-card">
          <span class="metric-label">Total Organizations</span>
          <div class="metric-value">{{ overview()?.totalTenants ?? 0 }}</div>
          <span class="metric-subtext">Across all business verticals</span>
        </div>

        <div class="metric-card highlight-success">
          <span class="metric-label">Active Subscribers</span>
          <div class="metric-value text-success">{{ overview()?.activeTenants ?? 0 }}</div>
          <span class="metric-subtext">{{ overview()?.trialTenants ?? 0 }} in trial status</span>
        </div>

        <div class="metric-card">
          <span class="metric-label">Monthly Recurring Revenue</span>
          <div class="metric-value text-primary">{{ overview()?.monthlyRecurringRevenue ?? 0 | currency:'INR':'symbol':'1.0-0' }}</div>
          <span class="metric-subtext">MRR based on active plans</span>
        </div>

        <div class="metric-card">
          <span class="metric-label">Annual Run Rate (ARR)</span>
          <div class="metric-value text-warning">{{ overview()?.annualRecurringRevenue ?? 0 | currency:'INR':'symbol':'1.0-0' }}</div>
          <span class="metric-subtext">Annualized contracted volume</span>
        </div>
      </div>

      <!-- TABS -->
      <div class="nav-tabs">
        <button class="tab-btn" [class.active]="activeTab() === 'tenants'" (click)="activeTab.set('tenants')">
          <span>🏢 Tenant Organizations</span>
          <span class="badge">{{ tenants().length }}</span>
        </button>
        <button class="tab-btn" [class.active]="activeTab() === 'plans'" (click)="activeTab.set('plans')">
          <span>💎 Subscription Plans</span>
          <span class="badge">{{ plans().length }}</span>
        </button>
      </div>

      <!-- TAB 1: TENANT MANAGEMENT -->
      @if (activeTab() === 'tenants') {
        <div class="card">
          <div class="filter-bar">
            <div class="search-input-wrapper">
              <input type="text" [(ngModel)]="searchQuery" (input)="loadTenants()" placeholder="Search by name or tenant code...">
            </div>
            <div class="filter-group">
              <label>Status:</label>
              <select [(ngModel)]="statusFilter" (change)="loadTenants()">
                <option value="">All Statuses</option>
                <option value="Active">Active</option>
                <option value="Trial">Trial</option>
                <option value="Suspended">Suspended</option>
                <option value="Cancelled">Cancelled</option>
              </select>
            </div>
          </div>

          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Tenant Code</th>
                  <th>Organization Name</th>
                  <th>Currency</th>
                  <th>Current Plan</th>
                  <th>Subscription Status</th>
                  <th>Renewal / Period End</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (t of tenants(); track t.tenantId) {
                  <tr>
                    <td class="font-mono font-bold">{{ t.code }}</td>
                    <td><strong>{{ t.name }}</strong></td>
                    <td><span class="badge badge-neutral">{{ t.currency }}</span></td>
                    <td>
                      @if (t.planCode) {
                        <span class="plan-pill" [class]="t.planCode.toLowerCase()">{{ t.planName }}</span>
                      } @else {
                        <span class="text-muted">Unsubscribed</span>
                      }
                    </td>
                    <td>
                      @if (t.isActive && t.subscriptionStatus === 'Active') {
                        <span class="badge badge-success">Active</span>
                      } @else if (t.subscriptionStatus === 'Trial') {
                        <span class="badge badge-primary">Trial</span>
                      } @else if (!t.isActive || t.subscriptionStatus === 'Suspended') {
                        <span class="badge badge-danger">Suspended</span>
                      } @else {
                        <span class="badge badge-muted">{{ t.subscriptionStatus || 'Inactive' }}</span>
                      }
                    </td>
                    <td>{{ t.periodEnd ? (t.periodEnd | date:'mediumDate') : '—' }}</td>
                    <td>
                      @if (t.isActive) {
                        <button class="btn btn-sm btn-outline text-danger" (click)="suspendTenant(t)">Suspend</button>
                      } @else {
                        <button class="btn btn-sm btn-outline text-success" (click)="reactivateTenant(t)">Reactivate</button>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="7" class="text-center py-8 text-muted">
                      No tenant organizations found matching the criteria.
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }

      <!-- TAB 2: PLANS CATALOG -->
      @if (activeTab() === 'plans') {
        <div class="card">
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Tier & Name</th>
                  <th>Code</th>
                  <th>Monthly Rate</th>
                  <th>Annual Rate</th>
                  <th>User Quota</th>
                  <th>Branch / Godown</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                @for (p of plans(); track p.id) {
                  <tr>
                    <td>
                      <div class="font-bold">{{ p.name }}</div>
                      <div class="text-xs text-muted">{{ p.description }}</div>
                    </td>
                    <td><span class="font-mono font-bold">{{ p.code }}</span></td>
                    <td class="font-bold text-primary">{{ p.monthlyPrice | currency:p.currency:'symbol':'1.0-0' }}</td>
                    <td class="font-bold text-success">{{ p.annualPrice | currency:p.currency:'symbol':'1.0-0' }}</td>
                    <td>{{ p.maxUsers }} Users</td>
                    <td>{{ p.maxBranches }} Branches / {{ p.maxWarehouses }} Godowns</td>
                    <td>
                      @if (p.isActive) {
                        <span class="badge badge-success">Active</span>
                      } @else {
                        <span class="badge badge-muted">Archived</span>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }

      <!-- MODAL: PROVISION TENANT -->
      @if (showProvisionModal()) {
        <div class="modal-backdrop" (click)="closeModals()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>Provision Organization</h2>
              <button class="close-btn" (click)="closeModals()">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-row">
                <div class="form-group flex-1">
                  <label>Organization Code</label>
                  <input type="text" [(ngModel)]="newTenant.code" placeholder="e.g. ALPHA_TRADERS">
                </div>
                <div class="form-group flex-1">
                  <label>Currency</label>
                  <input type="text" [(ngModel)]="newTenant.currency" placeholder="INR">
                </div>
              </div>
              <div class="form-group">
                <label>Legal Business Name</label>
                <input type="text" [(ngModel)]="newTenant.name" placeholder="Alpha Traders Pvt Ltd">
              </div>
              <div class="form-row">
                <div class="form-group flex-1">
                  <label>Initial Plan</label>
                  <select [(ngModel)]="newTenant.planId">
                    @for (plan of plans(); track plan.id) {
                      <option [value]="plan.id">{{ plan.name }} ({{ plan.monthlyPrice | currency:plan.currency:'symbol':'1.0-0' }}/mo)</option>
                    }
                  </select>
                </div>
                <div class="form-group flex-1">
                  <label>Billing Cycle</label>
                  <select [(ngModel)]="newTenant.billingCycle">
                    <option value="Monthly">Monthly</option>
                    <option value="Annual">Annual (Save 15%)</option>
                  </select>
                </div>
              </div>
              <div class="form-group">
                <label>Administrator Email</label>
                <input type="email" [(ngModel)]="newTenant.adminEmail" placeholder="admin@alphatraders.com">
              </div>
              <div class="form-row">
                <div class="form-group flex-1">
                  <label>Admin Full Name</label>
                  <input type="text" [(ngModel)]="newTenant.adminFullName" placeholder="Rajesh Kumar">
                </div>
                <div class="form-group flex-1">
                  <label>Initial Password</label>
                  <input type="password" [(ngModel)]="newTenant.adminPassword" placeholder="••••••••">
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-outline" (click)="closeModals()">Cancel</button>
              <button class="btn btn-primary" (click)="saveTenantProvision()">Provision Organization</button>
            </div>
          </div>
        </div>
      }

      <!-- MODAL: NEW PLAN -->
      @if (showPlanModal()) {
        <div class="modal-backdrop" (click)="closeModals()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>New Subscription Plan</h2>
              <button class="close-btn" (click)="closeModals()">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-row">
                <div class="form-group flex-1">
                  <label>Plan Code</label>
                  <input type="text" [(ngModel)]="newPlan.code" placeholder="e.g. GROWTH">
                </div>
                <div class="form-group flex-1">
                  <label>Plan Name</label>
                  <input type="text" [(ngModel)]="newPlan.name" placeholder="Growth Tier">
                </div>
              </div>
              <div class="form-row">
                <div class="form-group flex-1">
                  <label>Monthly Price (INR)</label>
                  <input type="number" [(ngModel)]="newPlan.monthlyPrice">
                </div>
                <div class="form-group flex-1">
                  <label>Annual Price (INR)</label>
                  <input type="number" [(ngModel)]="newPlan.annualPrice">
                </div>
              </div>
              <div class="form-row">
                <div class="form-group flex-1">
                  <label>Max Users</label>
                  <input type="number" [(ngModel)]="newPlan.maxUsers">
                </div>
                <div class="form-group flex-1">
                  <label>Max Branches</label>
                  <input type="number" [(ngModel)]="newPlan.maxBranches">
                </div>
                <div class="form-group flex-1">
                  <label>Max Warehouses</label>
                  <input type="number" [(ngModel)]="newPlan.maxWarehouses">
                </div>
              </div>
              <div class="form-group">
                <label>Description</label>
                <input type="text" [(ngModel)]="newPlan.description" placeholder="Ideal for rapidly expanding businesses">
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-outline" (click)="closeModals()">Cancel</button>
              <button class="btn btn-primary" (click)="saveNewPlan()">Save Plan</button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .platform-container {
      padding: 24px;
      max-width: 1300px;
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 16px;
    }

    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: #f3f4f6;
      margin: 0 0 6px 0;
    }

    .page-subtitle {
      color: #9ca3af;
      font-size: 0.9375rem;
      margin: 0;
    }

    .metrics-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 16px;
    }

    .metric-card {
      background: rgba(17, 24, 39, 0.75);
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 12px;
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 6px;
      backdrop-filter: blur(8px);
    }

    .metric-label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: #9ca3af;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .metric-value {
      font-size: 1.875rem;
      font-weight: 800;
      color: #f3f4f6;
    }

    .metric-subtext {
      font-size: 0.75rem;
      color: #6b7280;
    }

    .nav-tabs {
      display: flex;
      gap: 8px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
      padding-bottom: 8px;
    }

    .tab-btn {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 10px 16px;
      border-radius: 8px;
      border: none;
      background: transparent;
      color: #9ca3af;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.2s ease;
    }

    .tab-btn.active {
      background: rgba(59, 130, 246, 0.15);
      color: #60a5fa;
      border: 1px solid rgba(59, 130, 246, 0.3);
    }

    .card {
      background: rgba(17, 24, 39, 0.8);
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 12px;
      padding: 20px;
      backdrop-filter: blur(12px);
    }

    .filter-bar {
      display: flex;
      justify-content: space-between;
      gap: 16px;
      margin-bottom: 16px;
      flex-wrap: wrap;
    }

    .search-input-wrapper input {
      min-width: 300px;
    }

    .filter-group {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.875rem;
    }

    .data-table th {
      text-align: left;
      padding: 12px;
      font-size: 0.75rem;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: #9ca3af;
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
    }

    .data-table td {
      padding: 12px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.05);
      color: #f3f4f6;
    }

    .badge {
      font-size: 0.6875rem;
      font-weight: 700;
      padding: 2px 6px;
      border-radius: 999px;
    }

    .badge-primary { background: rgba(59, 130, 246, 0.2); color: #60a5fa; }
    .badge-success { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .badge-danger { background: rgba(239, 68, 68, 0.2); color: #f87171; }
    .badge-neutral { background: rgba(255, 255, 255, 0.1); color: #d1d5db; }
    .badge-muted { background: rgba(255, 255, 255, 0.05); color: #6b7280; }

    .plan-pill {
      font-size: 0.75rem;
      font-weight: 700;
      padding: 3px 8px;
      border-radius: 6px;
    }
    .plan-pill.starter { background: rgba(107, 114, 128, 0.2); color: #d1d5db; }
    .plan-pill.pro { background: rgba(59, 130, 246, 0.2); color: #60a5fa; }
    .plan-pill.enterprise { background: rgba(168, 85, 247, 0.2); color: #c084fc; }

    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.75);
      backdrop-filter: blur(6px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 16px;
    }

    .modal-dialog {
      background: #111827;
      border: 1px solid rgba(255, 255, 255, 0.15);
      border-radius: 12px;
      width: 100%;
      max-width: 540px;
    }

    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 20px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
    }

    .modal-header h2 { font-size: 1.25rem; margin: 0; }
    .close-btn { background: none; border: none; font-size: 1.5rem; color: #9ca3af; cursor: pointer; }

    .modal-body {
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 14px;
    }

    .modal-footer {
      padding: 14px 20px;
      border-top: 1px solid rgba(255, 255, 255, 0.1);
      display: flex;
      justify-content: flex-end;
      gap: 10px;
    }

    .form-row {
      display: flex;
      gap: 12px;
    }

    .flex-1 { flex: 1; }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .form-group label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: #9ca3af;
    }

    input, select {
      background: rgba(0, 0, 0, 0.4);
      border: 1px solid rgba(255, 255, 255, 0.15);
      border-radius: 6px;
      padding: 8px 12px;
      color: #fff;
      font-size: 0.875rem;
    }

    .btn {
      padding: 8px 14px;
      border-radius: 6px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      border: 1px solid transparent;
      transition: all 0.2s;
    }

    .btn-primary { background: #3b82f6; color: #fff; }
    .btn-primary:hover { background: #2563eb; }

    .btn-outline { background: transparent; border-color: rgba(255, 255, 255, 0.2); color: #e5e7eb; }
    .btn-outline:hover { background: rgba(255, 255, 255, 0.05); }

    .btn-sm { padding: 4px 10px; font-size: 0.75rem; }
    .text-success { color: #34d399; }
    .text-primary { color: #60a5fa; }
    .text-warning { color: #fbbf24; }
    .text-danger { color: #f87171; }
  `]
})
export class PlatformAdminComponent implements OnInit {
  private readonly subService = inject(SubscriptionService);
  private readonly toast = inject(ToastService);

  activeTab = signal<'tenants' | 'plans'>('tenants');
  overview = signal<PlatformOverviewDto | null>(null);
  tenants = signal<PlatformTenantSummaryDto[]>([]);
  plans = signal<SubscriptionPlanDto[]>([]);

  searchQuery = '';
  statusFilter = '';

  showProvisionModal = signal(false);
  showPlanModal = signal(false);

  newTenant = {
    code: '',
    name: '',
    businessType: 1, // Trading
    currency: 'INR',
    planId: '',
    billingCycle: 'Monthly' as BillingCycle,
    adminEmail: '',
    adminFullName: '',
    adminPassword: ''
  };

  newPlan = {
    code: '',
    name: '',
    tier: 'Starter' as PlanTier,
    description: '',
    monthlyPrice: 1499,
    annualPrice: 14990,
    maxUsers: 10,
    maxBranches: 4,
    maxWarehouses: 4,
    maxMonthlyTransactions: 5000,
    storageGb: 20,
    allowedModules: ['Trading', 'Finance', 'Tax', 'Reporting']
  };

  ngOnInit(): void {
    this.loadOverview();
    this.loadTenants();
    this.loadPlans();
  }

  loadOverview(): void {
    this.subService.getPlatformOverview().subscribe({
      next: (res) => {
        if (res.success) this.overview.set(res.data);
      },
      error: () => this.toast.showError('Failed to load platform overview')
    });
  }

  loadTenants(): void {
    this.subService.getPlatformTenants(this.searchQuery, this.statusFilter).subscribe({
      next: (res) => {
        if (res.success) this.tenants.set(res.data);
      },
      error: () => this.toast.showError('Failed to load tenants list')
    });
  }

  loadPlans(): void {
    this.subService.getPlans().subscribe({
      next: (res) => {
        if (res.success) {
          this.plans.set(res.data);
          if (res.data.length > 0 && !this.newTenant.planId) {
            this.newTenant.planId = res.data[0].id;
          }
        }
      },
      error: () => this.toast.showError('Failed to load subscription plans')
    });
  }

  openProvisionModal(): void {
    this.newTenant = {
      code: '',
      name: '',
      businessType: 1,
      currency: 'INR',
      planId: this.plans().length > 0 ? this.plans()[0].id : '',
      billingCycle: 'Monthly',
      adminEmail: '',
      adminFullName: '',
      adminPassword: ''
    };
    this.showProvisionModal.set(true);
  }

  openPlanModal(): void {
    this.newPlan = {
      code: '',
      name: '',
      tier: 'Starter',
      description: '',
      monthlyPrice: 1499,
      annualPrice: 14990,
      maxUsers: 10,
      maxBranches: 4,
      maxWarehouses: 4,
      maxMonthlyTransactions: 5000,
      storageGb: 20,
      allowedModules: ['Trading', 'Finance', 'Tax', 'Reporting']
    };
    this.showPlanModal.set(true);
  }

  closeModals(): void {
    this.showProvisionModal.set(false);
    this.showPlanModal.set(false);
  }

  saveTenantProvision(): void {
    if (!this.newTenant.code.trim() || !this.newTenant.name.trim() || !this.newTenant.planId) {
      this.toast.showError('Please fill in required organization details');
      return;
    }
    this.subService.provisionTenant(this.newTenant).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess(`Organization ${res.data.name} provisioned successfully!`);
          this.closeModals();
          this.loadTenants();
          this.loadOverview();
        }
      },
      error: (err) => {
        const msg = err.error?.errors?.[0]?.message || 'Failed to provision tenant';
        this.toast.showError(msg);
      }
    });
  }

  saveNewPlan(): void {
    if (!this.newPlan.code.trim() || !this.newPlan.name.trim()) {
      this.toast.showError('Please specify plan code and name');
      return;
    }
    this.subService.createPlan(this.newPlan).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Subscription plan created');
          this.closeModals();
          this.loadPlans();
        }
      },
      error: () => this.toast.showError('Failed to create plan')
    });
  }

  suspendTenant(t: PlatformTenantSummaryDto): void {
    if (confirm(`Suspend organization ${t.name}? Users will be unable to sign in.`)) {
      this.subService.suspendTenant(t.tenantId).subscribe({
        next: () => {
          this.toast.showSuccess(`Tenant ${t.name} suspended`);
          this.loadTenants();
          this.loadOverview();
        },
        error: () => this.toast.showError('Failed to suspend tenant')
      });
    }
  }

  reactivateTenant(t: PlatformTenantSummaryDto): void {
    this.subService.reactivateTenant(t.tenantId).subscribe({
      next: () => {
        this.toast.showSuccess(`Tenant ${t.name} reactivated`);
        this.loadTenants();
        this.loadOverview();
      },
      error: () => this.toast.showError('Failed to reactivate tenant')
    });
  }
}
