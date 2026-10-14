import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  SubscriptionService,
  TenantSubscriptionDto,
  EntitlementStatusDto,
  SubscriptionPlanDto,
  SubscriptionInvoiceDto,
  BillingCycle,
  PlanTier
} from '../../core/services/subscription.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-tenant-billing',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="billing-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Subscription & Billing</h1>
          <p class="page-subtitle">Manage your organization's subscription tier, entitlement quotas, renewal cycles, and invoice history.</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-outline" (click)="loadAllData()">
            <span>🔄 Refresh</span>
          </button>
        </div>
      </div>

      @if (loading()) {
        <div class="loading-state">
          <div class="spinner"></div>
          <p>Loading subscription details...</p>
        </div>
      } @else {
        <!-- CURRENT SUBSCRIPTION HERO -->
        @if (subscription(); as sub) {
          <div class="hero-card glass-panel" [class.trial-banner]="sub.status === 'Trial'">
            <div class="hero-header">
              <div class="hero-title-group">
                <span class="plan-badge tier-{{ sub.planTier.toLowerCase() }}">{{ sub.planTier }}</span>
                <h2>{{ sub.planName }}</h2>
                <span class="status-pill status-{{ sub.status.toLowerCase() }}">{{ sub.status }}</span>
              </div>
              <div class="hero-actions">
                <button class="btn btn-outline" (click)="openCancelModal()" [disabled]="sub.status === 'Cancelled'">
                  Cancel Subscription
                </button>
              </div>
            </div>

            <div class="hero-grid">
              <div class="hero-item">
                <span class="item-label">Billing Cycle</span>
                <span class="item-value">{{ sub.billingCycle }}</span>
              </div>
              <div class="hero-item">
                <span class="item-label">Current Period</span>
                <span class="item-value">{{ sub.currentPeriodStart | date:'mediumDate' }} – {{ sub.currentPeriodEnd | date:'mediumDate' }}</span>
              </div>
              <div class="hero-item">
                <span class="item-label">Days Remaining</span>
                <span class="item-value font-mono" [class.text-warning]="sub.daysRemaining <= 7">
                  {{ sub.daysRemaining }} days
                </span>
              </div>
              <div class="hero-item">
                <span class="item-label">Auto Renew</span>
                <span class="item-value">{{ sub.autoRenew ? 'Enabled' : 'Disabled' }}</span>
              </div>
            </div>

            @if (sub.status === 'Trial') {
              <div class="trial-alert">
                <span>⏱️ You are currently on a 14-day free trial. Choose a plan below to avoid service interruption.</span>
              </div>
            }
          </div>
        }

        <!-- USAGE & ENTITLEMENTS -->
        @if (entitlements(); as ent) {
          <div class="card glass-panel usage-section">
            <h3 class="section-title">Quota Usage & Entitlements</h3>
            <p class="section-subtitle">Real-time resource allocation under your current {{ ent.planName }} tier.</p>

            <div class="quotas-grid">
              <!-- Users Quota -->
              <div class="quota-card" [class.limit-reached]="ent.hasUserLimitReached">
                <div class="quota-header">
                  <span class="quota-name">👥 Active Users</span>
                  <span class="quota-count font-mono">{{ ent.currentUsers }} / {{ ent.maxUsers }}</span>
                </div>
                <div class="progress-bar-bg">
                  <div class="progress-bar-fill" [style.width.%]="getPercent(ent.currentUsers, ent.maxUsers)"
                       [class.fill-danger]="ent.hasUserLimitReached"></div>
                </div>
                <span class="quota-footer">
                  {{ ent.hasUserLimitReached ? '⚠️ Quota limit reached!' : (ent.maxUsers - ent.currentUsers) + ' seats available' }}
                </span>
              </div>

              <!-- Branches Quota -->
              <div class="quota-card" [class.limit-reached]="ent.hasBranchLimitReached">
                <div class="quota-header">
                  <span class="quota-name">🏢 Business Branches</span>
                  <span class="quota-count font-mono">{{ ent.currentBranches }} / {{ ent.maxBranches }}</span>
                </div>
                <div class="progress-bar-bg">
                  <div class="progress-bar-fill" [style.width.%]="getPercent(ent.currentBranches, ent.maxBranches)"
                       [class.fill-danger]="ent.hasBranchLimitReached"></div>
                </div>
                <span class="quota-footer">
                  {{ ent.hasBranchLimitReached ? '⚠️ Quota limit reached!' : (ent.maxBranches - ent.currentBranches) + ' branches available' }}
                </span>
              </div>

              <!-- Godowns Quota -->
              <div class="quota-card" [class.limit-reached]="ent.hasWarehouseLimitReached">
                <div class="quota-header">
                  <span class="quota-name">📦 Godowns / Warehouses</span>
                  <span class="quota-count font-mono">{{ ent.currentWarehouses }} / {{ ent.maxWarehouses }}</span>
                </div>
                <div class="progress-bar-bg">
                  <div class="progress-bar-fill" [style.width.%]="getPercent(ent.currentWarehouses, ent.maxWarehouses)"
                       [class.fill-danger]="ent.hasWarehouseLimitReached"></div>
                </div>
                <span class="quota-footer">
                  {{ ent.hasWarehouseLimitReached ? '⚠️ Quota limit reached!' : (ent.maxWarehouses - ent.currentWarehouses) + ' locations available' }}
                </span>
              </div>
            </div>

            <!-- Allowed Modules -->
            <div class="modules-group">
              <span class="modules-label">Unlocked Module Suites:</span>
              <div class="tags-row">
                @for (mod of ent.allowedModules; track mod) {
                  <span class="module-tag">✓ {{ mod }}</span>
                }
              </div>
            </div>
          </div>
        }

        <!-- PLANS CATALOG & SWITCHER -->
        <div class="plans-section">
          <div class="plans-header">
            <div>
              <h3 class="section-title">Upgrade or Switch Plan</h3>
              <p class="section-subtitle">Scale your business capacity with feature tiers designed for every operational stage.</p>
            </div>

            <!-- Billing Cycle Switcher -->
            <div class="cycle-toggle-group">
              <button class="cycle-btn" [class.active]="selectedCycle() === 'Monthly'" (click)="selectedCycle.set('Monthly')">
                Monthly Billing
              </button>
              <button class="cycle-btn" [class.active]="selectedCycle() === 'Annual'" (click)="selectedCycle.set('Annual')">
                Annual Billing <span class="save-badge">Save ~17%</span>
              </button>
            </div>
          </div>

          <div class="plans-grid">
            @for (plan of plans(); track plan.id) {
              <div class="plan-card glass-panel" [class.current-plan-card]="subscription()?.planId === plan.id">
                @if (subscription()?.planId === plan.id) {
                  <div class="current-badge">CURRENT PLAN</div>
                }
                <div class="plan-header">
                  <span class="plan-tier-label tier-{{ plan.tier.toLowerCase() }}">{{ plan.tier }}</span>
                  <h4 class="plan-name">{{ plan.name }}</h4>
                  <p class="plan-desc">{{ plan.description }}</p>
                </div>

                <div class="plan-pricing">
                  <span class="price-currency">{{ plan.currency === 'INR' ? '₹' : '$' }}</span>
                  <span class="price-amount">
                    {{ selectedCycle() === 'Monthly' ? (plan.monthlyPrice | number:'1.0-0') : (plan.annualPrice | number:'1.0-0') }}
                  </span>
                  <span class="price-period">/ {{ selectedCycle() === 'Monthly' ? 'month' : 'year' }}</span>
                </div>

                <div class="plan-features">
                  <div class="feature-item">
                    <span class="feature-icon">✓</span>
                    <span>Up to <strong>{{ plan.maxUsers }}</strong> Users</span>
                  </div>
                  <div class="feature-item">
                    <span class="feature-icon">✓</span>
                    <span>Up to <strong>{{ plan.maxBranches }}</strong> Branches</span>
                  </div>
                  <div class="feature-item">
                    <span class="feature-icon">✓</span>
                    <span>Up to <strong>{{ plan.maxWarehouses }}</strong> Warehouses</span>
                  </div>
                  <div class="feature-item">
                    <span class="feature-icon">✓</span>
                    <span><strong>{{ plan.maxMonthlyTransactions | number }}</strong> txns/month</span>
                  </div>
                  <div class="feature-item">
                    <span class="feature-icon">✓</span>
                    <span><strong>{{ plan.storageGb }} GB</strong> Document Storage</span>
                  </div>
                </div>

                <div class="plan-actions">
                  @if (subscription()?.planId === plan.id) {
                    <button class="btn btn-secondary btn-block" disabled>Active Plan</button>
                  } @else {
                    <button class="btn btn-primary btn-block" (click)="confirmPlanChange(plan)">
                      {{ plan.tier === 'Enterprise' ? 'Upgrade to Enterprise' : 'Switch to ' + plan.name }}
                    </button>
                  }
                </div>
              </div>
            }
          </div>
        </div>

        <!-- BILLING INVOICES & PAYMENTS -->
        <div class="card glass-panel invoices-section">
          <div class="table-header">
            <div>
              <h3 class="section-title">Billing Invoices & Receipts</h3>
              <p class="section-subtitle">History of billing statements and automated payment receipts.</p>
            </div>
          </div>

          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Invoice #</th>
                  <th>Billing Period</th>
                  <th>Amount</th>
                  <th>Status</th>
                  <th>Paid Date</th>
                  <th>Payment Ref</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (inv of invoices(); track inv.id) {
                  <tr>
                    <td class="font-mono text-primary font-bold">{{ inv.invoiceNumber }}</td>
                    <td>{{ inv.periodStart | date:'mediumDate' }} – {{ inv.periodEnd | date:'mediumDate' }}</td>
                    <td class="font-mono">{{ inv.amount | currency:inv.currency:'symbol':'1.2-2' }}</td>
                    <td>
                      <span class="badge status-{{ inv.status.toLowerCase() }}">{{ inv.status }}</span>
                    </td>
                    <td>{{ inv.paidAt ? (inv.paidAt | date:'mediumDate') : '—' }}</td>
                    <td class="font-mono text-xs">{{ inv.paymentReference ?? '—' }}</td>
                    <td>
                      @if (inv.status === 'Pending') {
                        <button class="btn btn-sm btn-success" (click)="payInvoice(inv)">
                          💳 Pay Now
                        </button>
                      } @else {
                        <span class="text-muted text-xs">Settled</span>
                      }
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="7" class="empty-state">No billing invoices found.</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }

      <!-- CONFIRM PLAN CHANGE MODAL -->
      @if (pendingPlan(); as p) {
        <div class="modal-backdrop">
          <div class="modal glass-panel">
            <div class="modal-header">
              <h3>Confirm Plan Change</h3>
              <button class="btn-close" (click)="pendingPlan.set(null)">&times;</button>
            </div>
            <div class="modal-body">
              <p>Are you sure you want to change your organization subscription to:</p>
              <div class="modal-plan-summary">
                <span class="plan-badge tier-{{ p.tier.toLowerCase() }}">{{ p.tier }}</span>
                <h4>{{ p.name }}</h4>
                <p class="text-primary font-mono text-lg font-bold">
                  {{ (selectedCycle() === 'Monthly' ? p.monthlyPrice : p.annualPrice) | currency:p.currency:'symbol':'1.0-0' }} / {{ selectedCycle() }}
                </p>
              </div>
              <p class="modal-note">Your subscription period will be updated immediately and an invoice will be generated automatically.</p>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="pendingPlan.set(null)">Cancel</button>
              <button class="btn btn-primary" (click)="executePlanChange()">Confirm & Switch</button>
            </div>
          </div>
        </div>
      }

      <!-- CANCEL SUBSCRIPTION MODAL -->
      @if (showCancelModal()) {
        <div class="modal-backdrop">
          <div class="modal glass-panel">
            <div class="modal-header">
              <h3>Cancel Organization Subscription</h3>
              <button class="btn-close" (click)="showCancelModal.set(false)">&times;</button>
            </div>
            <div class="modal-body">
              <p>Are you sure you wish to cancel your subscription?</p>
              <div class="cancel-warning">
                ⚠️ Once cancelled, your subscription status will change to <strong>Cancelled</strong>. Your team will retain access until the end of the current billing cycle.
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="showCancelModal.set(false)">Keep Subscription</button>
              <button class="btn btn-danger" (click)="executeCancel()">Yes, Cancel Subscription</button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .billing-container {
      display: flex;
      flex-direction: column;
      gap: 24px;
      padding-bottom: 48px;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 16px;
    }

    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: #fff;
      margin: 0;
    }

    .page-subtitle {
      color: var(--text-muted, #94a3b8);
      margin-top: 4px;
      font-size: 0.95rem;
    }

    .loading-state {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      padding: 64px 0;
      gap: 16px;
      color: var(--text-muted, #94a3b8);
    }

    .spinner {
      width: 40px;
      height: 40px;
      border: 3px solid rgba(255,255,255,0.1);
      border-top-color: var(--primary, #3b82f6);
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }

    @keyframes spin {
      to { transform: rotate(360deg); }
    }

    /* HERO CARD */
    .hero-card {
      padding: 28px;
      border-radius: 16px;
      background: linear-gradient(135deg, rgba(30, 41, 59, 0.7), rgba(15, 23, 42, 0.8));
      border: 1px solid rgba(255, 255, 255, 0.1);
      position: relative;
      overflow: hidden;
    }

    .hero-card.trial-banner {
      border-color: rgba(245, 158, 11, 0.4);
      background: linear-gradient(135deg, rgba(40, 30, 15, 0.8), rgba(15, 23, 42, 0.85));
    }

    .hero-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 16px;
      margin-bottom: 24px;
    }

    .hero-title-group {
      display: flex;
      align-items: center;
      gap: 12px;
      flex-wrap: wrap;
    }

    .hero-title-group h2 {
      margin: 0;
      font-size: 1.5rem;
      font-weight: 700;
      color: #fff;
    }

    .plan-badge {
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      padding: 4px 10px;
      border-radius: 9999px;
      letter-spacing: 0.05em;
    }

    .tier-starter { background: rgba(59, 130, 246, 0.2); color: #60a5fa; border: 1px solid rgba(59, 130, 246, 0.4); }
    .tier-professional { background: rgba(168, 85, 247, 0.2); color: #c084fc; border: 1px solid rgba(168, 85, 247, 0.4); }
    .tier-enterprise { background: rgba(245, 158, 11, 0.2); color: #fbbf24; border: 1px solid rgba(245, 158, 11, 0.4); }

    .status-pill {
      font-size: 0.75rem;
      font-weight: 600;
      padding: 3px 8px;
      border-radius: 6px;
    }

    .status-active { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .status-trial { background: rgba(245, 158, 11, 0.2); color: #fbbf24; }
    .status-pastdue { background: rgba(239, 68, 68, 0.2); color: #f87171; }
    .status-cancelled { background: rgba(100, 116, 139, 0.2); color: #94a3b8; }
    .status-paid { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .status-pending { background: rgba(245, 158, 11, 0.2); color: #fbbf24; }

    .hero-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 16px;
      background: rgba(0, 0, 0, 0.2);
      padding: 16px 20px;
      border-radius: 12px;
      border: 1px solid rgba(255, 255, 255, 0.05);
    }

    .hero-item {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .item-label {
      font-size: 0.8rem;
      color: var(--text-muted, #94a3b8);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .item-value {
      font-size: 1.05rem;
      font-weight: 600;
      color: #f1f5f9;
    }

    .trial-alert {
      margin-top: 16px;
      padding: 12px 16px;
      border-radius: 8px;
      background: rgba(245, 158, 11, 0.15);
      border: 1px solid rgba(245, 158, 11, 0.3);
      color: #fbbf24;
      font-size: 0.9rem;
      font-weight: 500;
    }

    /* USAGE SECTION */
    .usage-section {
      padding: 24px;
    }

    .section-title {
      font-size: 1.25rem;
      font-weight: 700;
      color: #fff;
      margin: 0 0 4px 0;
    }

    .section-subtitle {
      color: var(--text-muted, #94a3b8);
      font-size: 0.875rem;
      margin: 0 0 20px 0;
    }

    .quotas-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
      gap: 16px;
      margin-bottom: 24px;
    }

    .quota-card {
      background: rgba(15, 23, 42, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.08);
      border-radius: 12px;
      padding: 18px;
      display: flex;
      flex-direction: column;
      gap: 10px;
    }

    .quota-card.limit-reached {
      border-color: rgba(239, 68, 68, 0.4);
      background: rgba(45, 15, 20, 0.4);
    }

    .quota-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .quota-name {
      font-weight: 600;
      color: #e2e8f0;
      font-size: 0.95rem;
    }

    .quota-count {
      font-size: 0.9rem;
      color: var(--primary, #3b82f6);
    }

    .progress-bar-bg {
      height: 8px;
      background: rgba(255, 255, 255, 0.1);
      border-radius: 4px;
      overflow: hidden;
    }

    .progress-bar-fill {
      height: 100%;
      background: linear-gradient(90deg, #3b82f6, #60a5fa);
      border-radius: 4px;
      transition: width 0.4s ease;
    }

    .progress-bar-fill.fill-danger {
      background: linear-gradient(90deg, #ef4444, #f87171);
    }

    .quota-footer {
      font-size: 0.8rem;
      color: var(--text-muted, #94a3b8);
    }

    .modules-group {
      display: flex;
      flex-direction: column;
      gap: 8px;
      padding-top: 12px;
      border-top: 1px solid rgba(255, 255, 255, 0.06);
    }

    .modules-label {
      font-size: 0.85rem;
      font-weight: 600;
      color: #94a3b8;
    }

    .tags-row {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }

    .module-tag {
      background: rgba(16, 185, 129, 0.12);
      color: #34d399;
      border: 1px solid rgba(16, 185, 129, 0.25);
      padding: 4px 10px;
      border-radius: 6px;
      font-size: 0.8rem;
      font-weight: 500;
    }

    /* PLANS CATALOG */
    .plans-section {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .plans-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 16px;
    }

    .cycle-toggle-group {
      display: flex;
      background: rgba(15, 23, 42, 0.8);
      padding: 4px;
      border-radius: 10px;
      border: 1px solid rgba(255, 255, 255, 0.1);
    }

    .cycle-btn {
      padding: 8px 16px;
      border-radius: 8px;
      border: none;
      background: transparent;
      color: var(--text-muted, #94a3b8);
      font-weight: 600;
      font-size: 0.85rem;
      cursor: pointer;
      display: flex;
      align-items: center;
      gap: 6px;
      transition: all 0.2s;
    }

    .cycle-btn.active {
      background: var(--primary, #3b82f6);
      color: #fff;
    }

    .save-badge {
      background: rgba(16, 185, 129, 0.25);
      color: #34d399;
      font-size: 0.7rem;
      padding: 2px 6px;
      border-radius: 4px;
    }

    .plans-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
      gap: 20px;
    }

    .plan-card {
      padding: 28px;
      border-radius: 16px;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      position: relative;
      border: 1px solid rgba(255, 255, 255, 0.1);
      background: rgba(30, 41, 59, 0.4);
      transition: transform 0.2s, border-color 0.2s;
    }

    .plan-card:hover {
      transform: translateY(-2px);
      border-color: rgba(59, 130, 246, 0.4);
    }

    .plan-card.current-plan-card {
      border: 2px solid var(--primary, #3b82f6);
      background: rgba(30, 41, 59, 0.7);
    }

    .current-badge {
      position: absolute;
      top: 12px;
      right: 12px;
      background: var(--primary, #3b82f6);
      color: #fff;
      font-size: 0.65rem;
      font-weight: 800;
      padding: 3px 8px;
      border-radius: 4px;
      letter-spacing: 0.05em;
    }

    .plan-header {
      margin-bottom: 20px;
    }

    .plan-tier-label {
      display: inline-block;
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      padding: 3px 8px;
      border-radius: 4px;
      margin-bottom: 8px;
    }

    .plan-name {
      font-size: 1.4rem;
      font-weight: 700;
      color: #fff;
      margin: 0 0 6px 0;
    }

    .plan-desc {
      color: var(--text-muted, #94a3b8);
      font-size: 0.85rem;
      margin: 0;
      min-height: 40px;
    }

    .plan-pricing {
      display: flex;
      align-items: baseline;
      gap: 4px;
      margin-bottom: 24px;
      padding-bottom: 20px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.06);
    }

    .price-currency {
      font-size: 1.25rem;
      color: #94a3b8;
    }

    .price-amount {
      font-size: 2.25rem;
      font-weight: 800;
      color: #fff;
      font-family: monospace;
    }

    .price-period {
      color: #94a3b8;
      font-size: 0.9rem;
    }

    .plan-features {
      display: flex;
      flex-direction: column;
      gap: 12px;
      margin-bottom: 28px;
    }

    .feature-item {
      display: flex;
      align-items: center;
      gap: 10px;
      font-size: 0.9rem;
      color: #e2e8f0;
    }

    .feature-icon {
      color: #10b981;
      font-weight: 700;
    }

    .btn-block {
      width: 100%;
      text-align: center;
      justify-content: center;
    }

    /* INVOICES SECTION */
    .invoices-section {
      padding: 24px;
    }

    .table-header {
      margin-bottom: 16px;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.9rem;
    }

    .data-table th, .data-table td {
      padding: 12px 16px;
      text-align: left;
      border-bottom: 1px solid rgba(255, 255, 255, 0.06);
    }

    .data-table th {
      color: #94a3b8;
      font-weight: 600;
      text-transform: uppercase;
      font-size: 0.75rem;
      letter-spacing: 0.05em;
    }

    .data-table tbody tr:hover {
      background: rgba(255, 255, 255, 0.02);
    }

    .badge {
      padding: 3px 8px;
      border-radius: 4px;
      font-size: 0.75rem;
      font-weight: 600;
    }

    /* MODALS */
    .modal-backdrop {
      position: fixed;
      top: 0; left: 0; right: 0; bottom: 0;
      background: rgba(0, 0, 0, 0.7);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 16px;
    }

    .modal {
      width: 100%;
      max-width: 480px;
      border-radius: 16px;
      background: #1e293b;
      border: 1px solid rgba(255, 255, 255, 0.15);
      overflow: hidden;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.5);
    }

    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 20px 24px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
    }

    .modal-header h3 {
      margin: 0;
      color: #fff;
      font-size: 1.25rem;
    }

    .btn-close {
      background: transparent;
      border: none;
      color: #94a3b8;
      font-size: 1.5rem;
      cursor: pointer;
    }

    .modal-body {
      padding: 24px;
      color: #e2e8f0;
    }

    .modal-plan-summary {
      background: rgba(15, 23, 42, 0.6);
      padding: 16px;
      border-radius: 10px;
      margin: 16px 0;
      text-align: center;
    }

    .modal-plan-summary h4 {
      margin: 8px 0;
      font-size: 1.2rem;
      color: #fff;
    }

    .modal-note {
      font-size: 0.85rem;
      color: #94a3b8;
    }

    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      padding: 16px 24px;
      border-top: 1px solid rgba(255, 255, 255, 0.1);
      background: rgba(15, 23, 42, 0.4);
    }

    .cancel-warning {
      background: rgba(239, 68, 68, 0.15);
      border: 1px solid rgba(239, 68, 68, 0.3);
      padding: 12px 16px;
      border-radius: 8px;
      color: #f87171;
      font-size: 0.9rem;
      margin-top: 16px;
    }
  `]
})
export class TenantBillingComponent implements OnInit {
  private readonly subscriptionService = inject(SubscriptionService);
  private readonly toast = inject(ToastService);

  readonly loading = signal<boolean>(true);
  readonly subscription = signal<TenantSubscriptionDto | null>(null);
  readonly entitlements = signal<EntitlementStatusDto | null>(null);
  readonly plans = signal<SubscriptionPlanDto[]>([]);
  readonly invoices = signal<SubscriptionInvoiceDto[]>([]);
  readonly selectedCycle = signal<BillingCycle>('Monthly');

  readonly pendingPlan = signal<SubscriptionPlanDto | null>(null);
  readonly showCancelModal = signal<boolean>(false);

  ngOnInit(): void {
    this.loadAllData();
  }

  loadAllData(): void {
    this.loading.set(true);

    this.subscriptionService.getCurrentSubscription().subscribe({
      next: (res) => {
        if (res.success) {
          this.subscription.set(res.data);
          this.selectedCycle.set(res.data.billingCycle);
        }
      },
      error: () => {
        // If current subscription not found, user might be on fresh setup
      }
    });

    this.subscriptionService.getEntitlements().subscribe({
      next: (res) => {
        if (res.success) this.entitlements.set(res.data);
      }
    });

    this.subscriptionService.getPlans().subscribe({
      next: (res) => {
        if (res.success) this.plans.set(res.data);
      }
    });

    this.subscriptionService.getInvoices().subscribe({
      next: (res) => {
        if (res.success) this.invoices.set(res.data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  getPercent(current: number, max: number): number {
    if (!max || max <= 0) return 100;
    return Math.min(Math.round((current / max) * 100), 100);
  }

  confirmPlanChange(plan: SubscriptionPlanDto): void {
    this.pendingPlan.set(plan);
  }

  executePlanChange(): void {
    const plan = this.pendingPlan();
    if (!plan) return;

    this.subscriptionService.changeSubscription({
      newPlanId: plan.id,
      billingCycle: this.selectedCycle()
    }).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess(`Plan switched to ${plan.name} successfully!`, 'Subscription Updated');
          this.pendingPlan.set(null);
          this.loadAllData();
        } else {
          this.toast.showError(res.errors?.[0]?.message || 'Failed to change plan.');
        }
      },
      error: (err) => {
        this.toast.showError(err.error?.errors?.[0]?.message || 'Network error updating subscription.');
      }
    });
  }

  openCancelModal(): void {
    this.showCancelModal.set(true);
  }

  executeCancel(): void {
    this.subscriptionService.cancelSubscription().subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Subscription has been marked as cancelled.', 'Cancelled');
          this.showCancelModal.set(false);
          this.loadAllData();
        } else {
          this.toast.showError(res.errors?.[0]?.message || 'Failed to cancel subscription.');
        }
      },
      error: (err) => {
        this.toast.showError(err.error?.errors?.[0]?.message || 'Error cancelling subscription.');
      }
    });
  }

  payInvoice(invoice: SubscriptionInvoiceDto): void {
    this.subscriptionService.payInvoice(invoice.id).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess(`Invoice ${invoice.invoiceNumber} paid successfully via Simulated Gateway.`, 'Payment Settled');
          this.loadAllData();
        } else {
          this.toast.showError(res.errors?.[0]?.message || 'Payment processing failed.');
        }
      },
      error: (err) => {
        this.toast.showError(err.error?.errors?.[0]?.message || 'Payment network failure.');
      }
    });
  }
}
