import { Component, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../core/services/auth.service';
import { SidebarService } from '../core/services/sidebar.service';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  template: `
    @if (sidebarService.isOpen()) {
      <div class="sidebar-backdrop" (click)="sidebarService.close()"></div>
    }

    <aside class="sidebar glass-panel" [class.open]="sidebarService.isOpen()">
      <div class="sidebar-mobile-header">
        <div class="mobile-brand">
          <span class="brand-badge">SaaS</span>
          <span class="brand-text">Navigation</span>
        </div>
        <button type="button" class="btn-close-sidebar" (click)="sidebarService.close()" aria-label="Close menu">&times;</button>
      </div>

      <div class="sidebar-section">
        <span class="section-label">General</span>
        <a routerLink="/dashboard" routerLinkActive="active" class="nav-item" id="nav-dashboard" (click)="onNavClick()">
          <span class="nav-icon">📊</span>
          <span class="nav-text">Dashboard</span>
        </a>
      </div>

      @if (canViewUsers() || canManageRoles()) {
        <div class="sidebar-section">
          <span class="section-label">Administration & RBAC</span>
          
          @if (canViewUsers()) {
            <a routerLink="/admin/users" routerLinkActive="active" class="nav-item" id="nav-users" (click)="onNavClick()">
              <span class="nav-icon">👥</span>
              <span class="nav-text">Users & Access</span>
            </a>
          }

          @if (canManageRoles()) {
            <a routerLink="/admin/roles" routerLinkActive="active" class="nav-item" id="nav-roles" (click)="onNavClick()">
              <span class="nav-icon">🛡️</span>
              <span class="nav-text">Roles & Permissions</span>
            </a>
          }

          <a routerLink="/customization" routerLinkActive="active" class="nav-item" id="nav-customization" (click)="onNavClick()">
            <span class="nav-icon">⚙️</span>
            <span class="nav-text">Customization & Workflows</span>
          </a>

          <a routerLink="/admin/subscription" routerLinkActive="active" class="nav-item" id="nav-subscription" (click)="onNavClick()">
            <span class="nav-icon">💳</span>
            <span class="nav-text">Subscription & Billing</span>
          </a>

          <a routerLink="/admin/platform" routerLinkActive="active" class="nav-item" id="nav-platform-admin" (click)="onNavClick()">
            <span class="nav-icon">🚀</span>
            <span class="nav-text">Platform Admin</span>
          </a>
        </div>
      }

      <div class="sidebar-section">
        <span class="section-label">Master Data</span>
        @if (canViewProducts()) {
          <a routerLink="/products" routerLinkActive="active" class="nav-item" id="nav-products" (click)="onNavClick()">
            <span class="nav-icon">📦</span>
            <span class="nav-text">Products & Pricing</span>
          </a>
        }
        @if (canViewParties()) {
          <a routerLink="/parties" routerLinkActive="active" class="nav-item" id="nav-parties" (click)="onNavClick()">
            <span class="nav-icon">👥</span>
            <span class="nav-text">Parties Directory</span>
          </a>
        }
        @if (canViewProducts()) {
          <a routerLink="/categories" routerLinkActive="active" class="nav-item" id="nav-categories" (click)="onNavClick()">
            <span class="nav-icon">📁</span>
            <span class="nav-text">Categories</span>
          </a>
          <a routerLink="/units" routerLinkActive="active" class="nav-item" id="nav-units" (click)="onNavClick()">
            <span class="nav-icon">⚖️</span>
            <span class="nav-text">Units of Measure</span>
          </a>
        }
        <a routerLink="/locations" routerLinkActive="active" class="nav-item" id="nav-locations" (click)="onNavClick()">
          <span class="nav-icon">🏢</span>
          <span class="nav-text">Branches & Godowns</span>
        </a>
      </div>

      @if (canViewPurchases() || canViewPayments()) {
        <div class="sidebar-section">
          <span class="section-label">Procurement & Payables</span>
          @if (canViewPurchases()) {
            <a routerLink="/procurement/orders" routerLinkActive="active" class="nav-item" id="nav-purchase-orders" (click)="onNavClick()">
              <span class="nav-icon">🛒</span>
              <span class="nav-text">Purchase Orders</span>
            </a>
            <a routerLink="/procurement/receipts" routerLinkActive="active" class="nav-item" id="nav-goods-receipts" (click)="onNavClick()">
              <span class="nav-icon">📥</span>
              <span class="nav-text">Goods Receipts (GRN)</span>
            </a>
            <a routerLink="/procurement/bills" routerLinkActive="active" class="nav-item" id="nav-purchase-bills" (click)="onNavClick()">
              <span class="nav-icon">🧾</span>
              <span class="nav-text">Vendor Bills</span>
            </a>
            @if (canCreatePurchases()) {
              <a routerLink="/procurement/bills/new" routerLinkActive="active" class="nav-item nav-item-sub" id="nav-new-purchase-bill" (click)="onNavClick()">
                <span class="nav-icon">➕</span>
                <span class="nav-text">New Purchase Bill</span>
              </a>
            }
          }
          @if (canViewPayments()) {
            <a routerLink="/procurement/payments" routerLinkActive="active" class="nav-item" id="nav-supplier-payments" (click)="onNavClick()">
              <span class="nav-icon">💳</span>
              <span class="nav-text">Disbursements</span>
            </a>
          }
        </div>
      }

      @if (canViewStock()) {
        <div class="sidebar-section">
          <span class="section-label">Inventory & Godowns</span>
          <a routerLink="/inventory/stock" routerLinkActive="active" class="nav-item" id="nav-stock-catalog" (click)="onNavClick()">
            <span class="nav-icon">📦</span>
            <span class="nav-text">On-Hand Stock</span>
          </a>
          <a routerLink="/inventory/ledger" routerLinkActive="active" class="nav-item" id="nav-stock-ledger" (click)="onNavClick()">
            <span class="nav-icon">📖</span>
            <span class="nav-text">Stock Ledger</span>
          </a>
          <a routerLink="/inventory/transfers" routerLinkActive="active" class="nav-item" id="nav-warehouse-transfers" (click)="onNavClick()">
            <span class="nav-icon">⇄</span>
            <span class="nav-text">Inter-Godown Transfers</span>
          </a>
          <a routerLink="/inventory/adjustments" routerLinkActive="active" class="nav-item" id="nav-stock-adjustments" (click)="onNavClick()">
            <span class="nav-icon">⚖️</span>
            <span class="nav-text">Stock Adjustments</span>
          </a>
          <a routerLink="/inventory/reconciliation" routerLinkActive="active" class="nav-item" id="nav-stock-reconciliation" (click)="onNavClick()">
            <span class="nav-icon">📐</span>
            <span class="nav-text">Reconciliation Report</span>
          </a>
        </div>
      }

      @if (canViewSales() || canViewPayments()) {
        <div class="sidebar-section">
          <span class="section-label">Sales & Distribution (O2C)</span>
          @if (canViewSales()) {
            <a routerLink="/sales/orders" routerLinkActive="active" class="nav-item" id="nav-sales-orders" (click)="onNavClick()">
              <span class="nav-icon">📈</span>
              <span class="nav-text">Sales Orders</span>
            </a>
            <a routerLink="/sales/deliveries" routerLinkActive="active" class="nav-item" id="nav-sales-deliveries" (click)="onNavClick()">
              <span class="nav-icon">🚚</span>
              <span class="nav-text">Dispatch Challans</span>
            </a>
            <a routerLink="/sales/invoices" routerLinkActive="active" class="nav-item" id="nav-sales-invoices" (click)="onNavClick()">
              <span class="nav-icon">🧾</span>
              <span class="nav-text">Sales Invoices</span>
            </a>
            @if (canCreateSales()) {
              <a routerLink="/sales/invoices/new" routerLinkActive="active" class="nav-item nav-item-sub" id="nav-new-sales-invoice" (click)="onNavClick()">
                <span class="nav-icon">➕</span>
                <span class="nav-text">New Sales Invoice</span>
              </a>
            }
          }
          @if (canViewPayments()) {
            <a routerLink="/sales/receipts" routerLinkActive="active" class="nav-item" id="nav-customer-receipts" (click)="onNavClick()">
              <span class="nav-icon">💰</span>
              <span class="nav-text">Customer Receipts</span>
            </a>
            @if (canCreatePayments()) {
              <a routerLink="/sales/receipts/new" routerLinkActive="active" class="nav-item nav-item-sub" id="nav-new-customer-receipt" (click)="onNavClick()">
                <span class="nav-icon">➕</span>
                <span class="nav-text">New Customer Receipt</span>
              </a>
            }
          }
          @if (canViewSales()) {
            <a routerLink="/sales/returns" routerLinkActive="active" class="nav-item" id="nav-sales-returns" (click)="onNavClick()">
              <span class="nav-icon">↩️</span>
              <span class="nav-text">Sales Returns</span>
            </a>
          }
        </div>
      }

      <div class="sidebar-section">
        <span class="section-label">Retail & POS</span>
        <a routerLink="/pos" routerLinkActive="active" class="nav-item" id="nav-pos-terminal" (click)="onNavClick()">
          <span class="nav-icon">🛒</span>
          <span class="nav-text">POS Express Counter</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Manufacturing & WIP</span>
        <a routerLink="/manufacturing/boms" routerLinkActive="active" class="nav-item" id="nav-mfg-boms" (click)="onNavClick()">
          <span class="nav-icon">⚙️</span>
          <span class="nav-text">Bills of Materials</span>
        </a>
        <a routerLink="/manufacturing/orders" routerLinkActive="active" class="nav-item" id="nav-mfg-orders" (click)="onNavClick()">
          <span class="nav-icon">🏭</span>
          <span class="nav-text">Production Orders</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Professional Services</span>
        <a routerLink="/services/projects" routerLinkActive="active" class="nav-item" id="nav-services-projects" (click)="onNavClick()">
          <span class="nav-icon">💼</span>
          <span class="nav-text">Project Portfolio</span>
        </a>
        <a routerLink="/services/timesheets" routerLinkActive="active" class="nav-item" id="nav-services-timesheets" (click)="onNavClick()">
          <span class="nav-icon">⏱️</span>
          <span class="nav-text">Timesheets & Billing</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Restaurant & F&B</span>
        <a routerLink="/restaurant/floor-plan" routerLinkActive="active" class="nav-item" id="nav-restaurant-floor-plan" (click)="onNavClick()">
          <span class="nav-icon">🍽️</span>
          <span class="nav-text">Floor Plan & POS</span>
        </a>
        <a routerLink="/restaurant/kds" routerLinkActive="active" class="nav-item" id="nav-restaurant-kds" (click)="onNavClick()">
          <span class="nav-icon">👨‍🍳</span>
          <span class="nav-text">Kitchen Display (KDS)</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Real Estate & Properties</span>
        <a routerLink="/realestate/properties" routerLinkActive="active" class="nav-item" id="nav-realestate-properties" (click)="onNavClick()">
          <span class="nav-icon">🏢</span>
          <span class="nav-text">Property Portfolio</span>
        </a>
        <a routerLink="/realestate/leases" routerLinkActive="active" class="nav-item" id="nav-realestate-leases" (click)="onNavClick()">
          <span class="nav-icon">📜</span>
          <span class="nav-text">Leases & Rent Roll</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Logistics & Fleet</span>
        <a routerLink="/logistics/fleet" routerLinkActive="active" class="nav-item" id="nav-logistics-fleet" (click)="onNavClick()">
          <span class="nav-icon">🚛</span>
          <span class="nav-text">Fleet & Drivers</span>
        </a>
        <a routerLink="/logistics/trips" routerLinkActive="active" class="nav-item" id="nav-logistics-trips" (click)="onNavClick()">
          <span class="nav-icon">🗺️</span>
          <span class="nav-text">Trips & Manifests</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Agriculture & Commodities</span>
        <a routerLink="/agriculture/procurement" routerLinkActive="active" class="nav-item" id="nav-agri-procurement" (click)="onNavClick()">
          <span class="nav-icon">🌾</span>
          <span class="nav-text">Procurement & Mandi</span>
        </a>
        <a routerLink="/agriculture/storage" routerLinkActive="active" class="nav-item" id="nav-agri-storage" (click)="onNavClick()">
          <span class="nav-icon">🏬</span>
          <span class="nav-text">Silos & Cold Storage</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Payroll & HR</span>
        <a routerLink="/payroll" routerLinkActive="active" class="nav-item" id="nav-payroll" (click)="onNavClick()">
          <span class="nav-icon">👥</span>
          <span class="nav-text">Payroll & Leaves</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Fixed Assets</span>
        <a routerLink="/assets" routerLinkActive="active" class="nav-item" id="nav-assets" (click)="onNavClick()">
          <span class="nav-icon">🏢</span>
          <span class="nav-text">Asset Register & Depr</span>
        </a>
      </div>

      @if (canViewPayments() || canViewReceivables() || canViewPayables() || canViewExpenses()) {
        <div class="sidebar-section">
          <span class="section-label">Finance & Settlements</span>
          @if (canViewPayments()) {
            <a routerLink="/payments/supplier-payments" routerLinkActive="active" class="nav-item" id="nav-supplier-settlements" (click)="onNavClick()">
              <span class="nav-icon">💳</span>
              <span class="nav-text">Supplier Settlements</span>
            </a>
          }
          @if (canViewReceivables()) {
            <a routerLink="/payments/receivables" routerLinkActive="active" class="nav-item" id="nav-receivables-aging" (click)="onNavClick()">
              <span class="nav-icon">📈</span>
              <span class="nav-text">Receivables & Aging</span>
            </a>
          }
          @if (canViewPayables()) {
            <a routerLink="/payments/payables" routerLinkActive="active" class="nav-item" id="nav-payables-aging" (click)="onNavClick()">
              <span class="nav-icon">📉</span>
              <span class="nav-text">Payables & Aging</span>
            </a>
          }
          @if (canViewExpenses()) {
            <a routerLink="/payments/expenses" routerLinkActive="active" class="nav-item" id="nav-expenses" (click)="onNavClick()">
              <span class="nav-icon">🧾</span>
              <span class="nav-text">Expense Vouchers</span>
            </a>
          }
        </div>
      }

      @if (canViewAccounts() || canViewJournals() || canViewPeriods() || canViewLedger()) {
        <div class="sidebar-section">
          <span class="section-label">General Ledger & Accounting</span>
          @if (canViewAccounts()) {
            <a routerLink="/finance/accounts" routerLinkActive="active" class="nav-item" id="nav-chart-of-accounts" (click)="onNavClick()">
              <span class="nav-icon">🏛️</span>
              <span class="nav-text">Chart of Accounts</span>
            </a>
          }
          @if (canViewJournals()) {
            <a routerLink="/finance/journals" routerLinkActive="active" class="nav-item" id="nav-journal-entries" (click)="onNavClick()">
              <span class="nav-icon">📖</span>
              <span class="nav-text">Journal Entries</span>
            </a>
          }
          @if (canViewLedger()) {
            <a routerLink="/finance/ledger" routerLinkActive="active" class="nav-item" id="nav-general-ledger" (click)="onNavClick()">
              <span class="nav-icon">⚖️</span>
              <span class="nav-text">Ledger & Trial Balance</span>
            </a>
          }
          @if (canViewPeriods()) {
            <a routerLink="/finance/periods" routerLinkActive="active" class="nav-item" id="nav-financial-periods" (click)="onNavClick()">
              <span class="nav-icon">📅</span>
              <span class="nav-text">Fiscal Periods</span>
            </a>
          }
        </div>
      }

      @if (canViewTax()) {
        <div class="sidebar-section">
          <span class="section-label">Tax & Compliance (GST / VAT)</span>
          <a routerLink="/tax/configuration" routerLinkActive="active" class="nav-item" id="nav-tax-configuration" (click)="onNavClick()">
            <span class="nav-icon">🏛️</span>
            <span class="nav-text">Tax Configuration</span>
          </a>
          <a routerLink="/tax/rates" routerLinkActive="active" class="nav-item" id="nav-tax-rates" (click)="onNavClick()">
            <span class="nav-icon">📈</span>
            <span class="nav-text">Tax Rates & Schedules</span>
          </a>
          <a routerLink="/tax/hsn-sac" routerLinkActive="active" class="nav-item" id="nav-hsn-catalog" (click)="onNavClick()">
            <span class="nav-icon">🏷️</span>
            <span class="nav-text">HSN / SAC Catalog</span>
          </a>
          <a routerLink="/tax/simulator" routerLinkActive="active" class="nav-item" id="nav-tax-simulator" (click)="onNavClick()">
            <span class="nav-icon">⚡</span>
            <span class="nav-text">Tax Rule Simulator</span>
          </a>
        </div>
      }

      <div class="sidebar-section">
        <span class="section-label">Analytics & Intelligence</span>
        <a routerLink="/dashboard" routerLinkActive="active" class="nav-item" id="nav-analytics-dashboard" (click)="onNavClick()">
          <span class="nav-icon">📊</span>
          <span class="nav-text">Executive Dashboard</span>
        </a>
        @if (canViewReports()) {
          <a routerLink="/reports" routerLinkActive="active" class="nav-item" id="nav-reports-portal" (click)="onNavClick()">
            <span class="nav-icon">📑</span>
            <span class="nav-text">Reports Portal</span>
          </a>
        }
        <a routerLink="/ai-assistant" routerLinkActive="active" class="nav-item" id="nav-ai-assistant" (click)="onNavClick()">
          <span class="nav-icon">🤖</span>
          <span class="nav-text">AI Business Assistant</span>
        </a>
      </div>

      <div class="sidebar-section">
        <span class="section-label">Upcoming Modules</span>
        <div class="nav-item disabled">
          <span class="nav-icon">🏭</span>
          <span class="nav-text">Manufacturing Engine</span>
          <span class="tag-upcoming">Phase 13</span>
        </div>
      </div>
    </aside>
  `,
  styles: [`
    .sidebar-backdrop {
      display: none;
    }

    .sidebar-mobile-header {
      display: none;
    }

    .sidebar {
      width: 260px;
      height: calc(100vh - 64px);
      padding: 24px 16px;
      display: flex;
      flex-direction: column;
      gap: 24px;
      border-radius: 0;
      border-top: none;
      border-bottom: none;
      border-left: none;
      border-right: 1px solid var(--border-color);
      background: rgba(17, 24, 39, 0.75);
      backdrop-filter: blur(8px);
      overflow-y: auto;
      transition: transform 0.25s cubic-bezier(0.16, 1, 0.3, 1);
    }

    .sidebar-section {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .section-label {
      font-size: 0.6875rem;
      font-weight: 700;
      color: var(--text-dim);
      text-transform: uppercase;
      letter-spacing: 0.08em;
      padding: 0 12px 8px 12px;
    }

    .nav-item {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 9px 14px;
      border-radius: var(--radius-md);
      color: var(--text-muted);
      text-decoration: none;
      font-size: 0.875rem;
      font-weight: 600;
      transition: var(--transition);
      cursor: pointer;
    }

    .nav-item-sub {
      padding-left: 28px;
      font-size: 0.8125rem;
      color: var(--text-dim);
    }

    .nav-item:hover:not(.disabled) {
      color: var(--text-main);
      background: rgba(255, 255, 255, 0.05);
    }

    .nav-item.active {
      color: #ffffff;
      background: linear-gradient(135deg, rgba(99, 102, 241, 0.25), rgba(79, 70, 229, 0.15));
      border: 1px solid rgba(99, 102, 241, 0.3);
      box-shadow: 0 2px 8px rgba(99, 102, 241, 0.15);
    }

    .nav-item.disabled {
      opacity: 0.45;
      cursor: default;
    }

    .nav-icon {
      font-size: 1.1rem;
    }

    .nav-text {
      flex: 1;
    }

    .tag-upcoming {
      font-size: 0.625rem;
      padding: 2px 6px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.08);
      color: var(--text-dim);
      font-weight: 700;
    }

    @media (max-width: 768px) {
      .sidebar-backdrop {
        display: block;
        position: fixed;
        top: 0;
        left: 0;
        width: 100vw;
        height: 100vh;
        background: rgba(0, 0, 0, 0.65);
        backdrop-filter: blur(4px);
        z-index: 998;
        animation: fadeIn 0.2s ease;
      }

      .sidebar {
        position: fixed;
        top: 0;
        left: 0;
        height: 100vh;
        width: 280px;
        z-index: 999;
        transform: translateX(-100%);
        box-shadow: 0 0 35px rgba(0, 0, 0, 0.8);
        border-right: 1px solid rgba(255, 255, 255, 0.1);
      }

      .sidebar.open {
        transform: translateX(0);
      }

      .sidebar-mobile-header {
        display: flex;
        align-items: center;
        justify-content: space-between;
        padding-bottom: 16px;
        margin-bottom: 8px;
        border-bottom: 1px solid var(--border-color);
      }

      .mobile-brand {
        display: flex;
        align-items: center;
        gap: 8px;
      }

      .btn-close-sidebar {
        background: transparent;
        border: none;
        color: var(--text-muted);
        font-size: 1.5rem;
        cursor: pointer;
        padding: 0 4px;
        line-height: 1;
      }

      .btn-close-sidebar:hover {
        color: #ffffff;
      }
    }

    @keyframes fadeIn {
      from { opacity: 0; }
      to { opacity: 1; }
    }
  `]
})
export class SidebarComponent {
  private readonly authService = inject(AuthService);
  readonly sidebarService = inject(SidebarService);

  readonly canViewUsers = computed(() => this.authService.hasPermission('USER_VIEW'));
  readonly canManageRoles = computed(() => this.authService.hasPermission('ROLE_MANAGE'));
  readonly canViewProducts = computed(() => this.authService.hasPermission('PRODUCT_VIEW'));
  readonly canViewParties = computed(() => this.authService.hasPermission('PARTY_VIEW'));
  readonly canViewPurchases = computed(() => this.authService.hasPermission('PURCHASE_VIEW'));
  readonly canCreatePurchases = computed(() => this.authService.hasPermission('PURCHASE_CREATE'));
  readonly canViewPayments = computed(() => this.authService.hasPermission('PAYMENT_VIEW'));
  readonly canCreatePayments = computed(() => this.authService.hasPermission('PAYMENT_CREATE'));
  readonly canViewStock = computed(() => this.authService.hasPermission('STOCK_VIEW'));
  readonly canViewSales = computed(() => this.authService.hasPermission('SALES_VIEW'));
  readonly canCreateSales = computed(() => this.authService.hasPermission('SALES_CREATE'));
  readonly canViewReceivables = computed(() => this.authService.hasPermission('RECEIVABLE_VIEW'));
  readonly canViewPayables = computed(() => this.authService.hasPermission('PAYABLE_VIEW'));
  readonly canViewExpenses = computed(() => this.authService.hasPermission('EXPENSE_VIEW'));
  readonly canViewAccounts = computed(() => this.authService.hasPermission('ACCOUNT_VIEW'));
  readonly canViewJournals = computed(() => this.authService.hasPermission('JOURNAL_VIEW'));
  readonly canViewPeriods = computed(() => this.authService.hasPermission('PERIOD_VIEW'));
  readonly canViewLedger = computed(() => this.authService.hasPermission('LEDGER_VIEW'));
  readonly canViewTax = computed(() => this.authService.hasPermission('TAX_VIEW') || this.authService.hasPermission('ACCOUNT_VIEW'));
  readonly canViewReports = computed(() => this.authService.hasPermission('REPORT_VIEW') || this.authService.hasPermission('ACCOUNT_VIEW'));

  onNavClick(): void {
    if (typeof window !== 'undefined' && window.innerWidth <= 768) {
      this.sidebarService.close();
    }
  }
}
