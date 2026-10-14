import { Component, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../core/services/auth.service';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  template: `
    <aside class="sidebar glass-panel">
      <div class="sidebar-section">
        <span class="section-label">General</span>
        <a routerLink="/dashboard" routerLinkActive="active" class="nav-item" id="nav-dashboard">
          <span class="nav-icon">📊</span>
          <span class="nav-text">Dashboard</span>
        </a>
      </div>

      @if (canViewUsers() || canManageRoles()) {
        <div class="sidebar-section">
          <span class="section-label">Administration & RBAC</span>
          
          @if (canViewUsers()) {
            <a routerLink="/admin/users" routerLinkActive="active" class="nav-item" id="nav-users">
              <span class="nav-icon">👥</span>
              <span class="nav-text">Users & Access</span>
            </a>
          }

          @if (canManageRoles()) {
            <a routerLink="/admin/roles" routerLinkActive="active" class="nav-item" id="nav-roles">
              <span class="nav-icon">🛡️</span>
              <span class="nav-text">Roles & Permissions</span>
            </a>
          }
        </div>
      }

      <div class="sidebar-section">
        <span class="section-label">Master Data</span>
        @if (canViewProducts()) {
          <a routerLink="/products" routerLinkActive="active" class="nav-item" id="nav-products">
            <span class="nav-icon">📦</span>
            <span class="nav-text">Products & Pricing</span>
          </a>
        }
        @if (canViewParties()) {
          <a routerLink="/parties" routerLinkActive="active" class="nav-item" id="nav-parties">
            <span class="nav-icon">👥</span>
            <span class="nav-text">Parties Directory</span>
          </a>
        }
        @if (canViewProducts()) {
          <a routerLink="/categories" routerLinkActive="active" class="nav-item" id="nav-categories">
            <span class="nav-icon">📁</span>
            <span class="nav-text">Categories</span>
          </a>
          <a routerLink="/units" routerLinkActive="active" class="nav-item" id="nav-units">
            <span class="nav-icon">⚖️</span>
            <span class="nav-text">Units of Measure</span>
          </a>
        }
        <a routerLink="/locations" routerLinkActive="active" class="nav-item" id="nav-locations">
          <span class="nav-icon">🏢</span>
          <span class="nav-text">Branches & Godowns</span>
        </a>
      </div>

      @if (canViewPurchases() || canViewPayments()) {
        <div class="sidebar-section">
          <span class="section-label">Procurement & Payables</span>
          @if (canViewPurchases()) {
            <a routerLink="/procurement/orders" routerLinkActive="active" class="nav-item" id="nav-purchase-orders">
              <span class="nav-icon">🛒</span>
              <span class="nav-text">Purchase Orders</span>
            </a>
            <a routerLink="/procurement/receipts" routerLinkActive="active" class="nav-item" id="nav-goods-receipts">
              <span class="nav-icon">📥</span>
              <span class="nav-text">Goods Receipts (GRN)</span>
            </a>
            <a routerLink="/procurement/bills" routerLinkActive="active" class="nav-item" id="nav-purchase-bills">
              <span class="nav-icon">🧾</span>
              <span class="nav-text">Vendor Bills</span>
            </a>
          }
          @if (canViewPayments()) {
            <a routerLink="/procurement/payments" routerLinkActive="active" class="nav-item" id="nav-supplier-payments">
              <span class="nav-icon">💳</span>
              <span class="nav-text">Disbursements</span>
            </a>
          }
        </div>
      }

      @if (canViewStock()) {
        <div class="sidebar-section">
          <span class="section-label">Inventory & Godowns</span>
          <a routerLink="/inventory/stock" routerLinkActive="active" class="nav-item" id="nav-stock-catalog">
            <span class="nav-icon">📦</span>
            <span class="nav-text">On-Hand Stock</span>
          </a>
          <a routerLink="/inventory/ledger" routerLinkActive="active" class="nav-item" id="nav-stock-ledger">
            <span class="nav-icon">📖</span>
            <span class="nav-text">Stock Ledger</span>
          </a>
          <a routerLink="/inventory/transfers" routerLinkActive="active" class="nav-item" id="nav-warehouse-transfers">
            <span class="nav-icon">⇄</span>
            <span class="nav-text">Inter-Godown Transfers</span>
          </a>
          <a routerLink="/inventory/adjustments" routerLinkActive="active" class="nav-item" id="nav-stock-adjustments">
            <span class="nav-icon">⚖️</span>
            <span class="nav-text">Stock Adjustments</span>
          </a>
          <a routerLink="/inventory/reconciliation" routerLinkActive="active" class="nav-item" id="nav-stock-reconciliation">
            <span class="nav-icon">📐</span>
            <span class="nav-text">Reconciliation Report</span>
          </a>
        </div>
      }

      @if (canViewSales() || canViewPayments()) {
        <div class="sidebar-section">
          <span class="section-label">Sales & Distribution (O2C)</span>
          @if (canViewSales()) {
            <a routerLink="/sales/orders" routerLinkActive="active" class="nav-item" id="nav-sales-orders">
              <span class="nav-icon">📈</span>
              <span class="nav-text">Sales Orders</span>
            </a>
            <a routerLink="/sales/deliveries" routerLinkActive="active" class="nav-item" id="nav-sales-deliveries">
              <span class="nav-icon">🚚</span>
              <span class="nav-text">Dispatch Challans</span>
            </a>
            <a routerLink="/sales/invoices" routerLinkActive="active" class="nav-item" id="nav-sales-invoices">
              <span class="nav-icon">🧾</span>
              <span class="nav-text">Sales Invoices</span>
            </a>
          }
          @if (canViewPayments()) {
            <a routerLink="/sales/receipts" routerLinkActive="active" class="nav-item" id="nav-customer-receipts">
              <span class="nav-icon">💰</span>
              <span class="nav-text">Customer Receipts</span>
            </a>
          }
          @if (canViewSales()) {
            <a routerLink="/sales/returns" routerLinkActive="active" class="nav-item" id="nav-sales-returns">
              <span class="nav-icon">↩️</span>
              <span class="nav-text">Sales Returns</span>
            </a>
          }
        </div>
      }

      @if (canViewPayments() || canViewReceivables() || canViewPayables() || canViewExpenses()) {
        <div class="sidebar-section">
          <span class="section-label">Finance & Settlements</span>
          @if (canViewPayments()) {
            <a routerLink="/payments/supplier-payments" routerLinkActive="active" class="nav-item" id="nav-supplier-settlements">
              <span class="nav-icon">💳</span>
              <span class="nav-text">Supplier Settlements</span>
            </a>
          }
          @if (canViewReceivables()) {
            <a routerLink="/payments/receivables" routerLinkActive="active" class="nav-item" id="nav-receivables-aging">
              <span class="nav-icon">📈</span>
              <span class="nav-text">Receivables & Aging</span>
            </a>
          }
          @if (canViewPayables()) {
            <a routerLink="/payments/payables" routerLinkActive="active" class="nav-item" id="nav-payables-aging">
              <span class="nav-icon">📉</span>
              <span class="nav-text">Payables & Aging</span>
            </a>
          }
          @if (canViewExpenses()) {
            <a routerLink="/payments/expenses" routerLinkActive="active" class="nav-item" id="nav-expenses">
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
            <a routerLink="/finance/accounts" routerLinkActive="active" class="nav-item" id="nav-chart-of-accounts">
              <span class="nav-icon">🏛️</span>
              <span class="nav-text">Chart of Accounts</span>
            </a>
          }
          @if (canViewJournals()) {
            <a routerLink="/finance/journals" routerLinkActive="active" class="nav-item" id="nav-journal-entries">
              <span class="nav-icon">📖</span>
              <span class="nav-text">Journal Entries</span>
            </a>
          }
          @if (canViewLedger()) {
            <a routerLink="/finance/ledger" routerLinkActive="active" class="nav-item" id="nav-general-ledger">
              <span class="nav-icon">⚖️</span>
              <span class="nav-text">Ledger & Trial Balance</span>
            </a>
          }
          @if (canViewPeriods()) {
            <a routerLink="/finance/periods" routerLinkActive="active" class="nav-item" id="nav-financial-periods">
              <span class="nav-icon">📅</span>
              <span class="nav-text">Fiscal Periods</span>
            </a>
          }
        </div>
      }

      @if (canViewTax()) {
        <div class="sidebar-section">
          <span class="section-label">Tax & Compliance (GST / VAT)</span>
          <a routerLink="/tax/configuration" routerLinkActive="active" class="nav-item" id="nav-tax-configuration">
            <span class="nav-icon">🏛️</span>
            <span class="nav-text">Tax Configuration</span>
          </a>
          <a routerLink="/tax/rates" routerLinkActive="active" class="nav-item" id="nav-tax-rates">
            <span class="nav-icon">📈</span>
            <span class="nav-text">Tax Rates & Schedules</span>
          </a>
          <a routerLink="/tax/hsn-sac" routerLinkActive="active" class="nav-item" id="nav-hsn-catalog">
            <span class="nav-icon">🏷️</span>
            <span class="nav-text">HSN / SAC Catalog</span>
          </a>
          <a routerLink="/tax/simulator" routerLinkActive="active" class="nav-item" id="nav-tax-simulator">
            <span class="nav-icon">⚡</span>
            <span class="nav-text">Tax Rule Simulator</span>
          </a>
        </div>
      }

      <div class="sidebar-section">
        <span class="section-label">Analytics & Intelligence</span>
        <a routerLink="/dashboard" routerLinkActive="active" class="nav-item" id="nav-analytics-dashboard">
          <span class="nav-icon">📊</span>
          <span class="nav-text">Executive Dashboard</span>
        </a>
        @if (canViewReports()) {
          <a routerLink="/reports" routerLinkActive="active" class="nav-item" id="nav-reports-portal">
            <span class="nav-icon">📑</span>
            <span class="nav-text">Reports Portal</span>
          </a>
        }
      </div>

      <div class="sidebar-section">
        <span class="section-label">Upcoming Modules</span>
        <div class="nav-item disabled">
          <span class="nav-icon">🏭</span>
          <span class="nav-text">Manufacturing Engine</span>
          <span class="tag-upcoming">Phase 12</span>
        </div>
      </div>
    </aside>
  `,
  styles: [`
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
      background: rgba(17, 24, 39, 0.7);
      overflow-y: auto;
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
      padding: 10px 14px;
      border-radius: var(--radius-md);
      color: var(--text-muted);
      text-decoration: none;
      font-size: 0.875rem;
      font-weight: 600;
      transition: var(--transition);
      cursor: pointer;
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
      font-size: 1.125rem;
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
  `]
})
export class SidebarComponent {
  private readonly authService = inject(AuthService);

  readonly canViewUsers = computed(() => this.authService.hasPermission('USER_VIEW'));
  readonly canManageRoles = computed(() => this.authService.hasPermission('ROLE_MANAGE'));
  readonly canViewProducts = computed(() => this.authService.hasPermission('PRODUCT_VIEW'));
  readonly canViewParties = computed(() => this.authService.hasPermission('PARTY_VIEW'));
  readonly canViewPurchases = computed(() => this.authService.hasPermission('PURCHASE_VIEW'));
  readonly canViewPayments = computed(() => this.authService.hasPermission('PAYMENT_VIEW'));
  readonly canViewStock = computed(() => this.authService.hasPermission('STOCK_VIEW'));
  readonly canViewSales = computed(() => this.authService.hasPermission('SALES_VIEW'));
  readonly canViewReceivables = computed(() => this.authService.hasPermission('RECEIVABLE_VIEW'));
  readonly canViewPayables = computed(() => this.authService.hasPermission('PAYABLE_VIEW'));
  readonly canViewExpenses = computed(() => this.authService.hasPermission('EXPENSE_VIEW'));
  readonly canViewAccounts = computed(() => this.authService.hasPermission('ACCOUNT_VIEW'));
  readonly canViewJournals = computed(() => this.authService.hasPermission('JOURNAL_VIEW'));
  readonly canViewPeriods = computed(() => this.authService.hasPermission('PERIOD_VIEW'));
  readonly canViewLedger = computed(() => this.authService.hasPermission('LEDGER_VIEW'));
  readonly canViewTax = computed(() => this.authService.hasPermission('TAX_VIEW') || this.authService.hasPermission('ACCOUNT_VIEW'));
  readonly canViewReports = computed(() => this.authService.hasPermission('REPORT_VIEW') || this.authService.hasPermission('ACCOUNT_VIEW'));
}
