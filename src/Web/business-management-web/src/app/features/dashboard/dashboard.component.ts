import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ReportsService } from '../../core/services/reports.service';
import { OwnerDashboard } from '../../core/models/reports.models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <div class="dashboard-page">
      <!-- Top Executive Header -->
      <div class="executive-header glass-panel">
        <div class="header-left">
          <div class="tenant-badge-row">
            <span class="badge badge-primary">Executive Command Center</span>
            <span class="tenant-code-badge">Tenant: {{ user()?.tenantId?.substring(0, 8) }}...</span>
          </div>
          <h1 class="header-title">Executive Business Dashboard</h1>
          <p class="header-subtitle">
            Welcome back, <strong>{{ user()?.fullName }}</strong>. Live financial position and operational intelligence.
          </p>
        </div>

        <div class="header-actions">
          <div class="period-selector">
            <button 
              *ngFor="let p of periods" 
              class="period-btn" 
              [class.active]="selectedPeriod() === p.id"
              (click)="onPeriodChange(p.id)">
              {{ p.label }}
            </button>
          </div>
          <a routerLink="/reports" class="btn btn-secondary" id="btn-open-reports">
            📑 Reports Portal
          </a>
        </div>
      </div>

      <!-- Quick Action Navigation Bar -->
      <div class="quick-actions-bar glass-panel">
        <span class="quick-actions-title">⚡ Quick Operations:</span>
        <div class="quick-actions-links">
          <a routerLink="/sales/invoices/new" class="quick-action-pill">
            <span>+</span> New Sales Invoice
          </a>
          <a routerLink="/procurement/bills/new" class="quick-action-pill">
            <span>+</span> Record Purchase Bill
          </a>
          <a routerLink="/payments/receipts/new" class="quick-action-pill">
            <span>+</span> Customer Receipt
          </a>
          <a routerLink="/payments/expenses/new" class="quick-action-pill">
            <span>+</span> Log Expense
          </a>
          <a routerLink="/inventory/transfers" class="quick-action-pill">
            <span>⇄</span> Stock Transfer
          </a>
        </div>
      </div>

      <!-- Loading / Error States -->
      @if (loading()) {
        <div class="loading-state glass-panel">
          <div class="spinner"></div>
          <p>Compiling real-time cross-module metrics and financial aggregates...</p>
        </div>
      } @else if (error()) {
        <div class="error-banner glass-panel">
          <span>⚠️ {{ error() }}</span>
          <button (click)="loadDashboard()" class="btn btn-sm btn-secondary">Retry</button>
        </div>
      } @else {
        @if (dashboard(); as d) {
        <!-- Primary Executive KPI Grid (8 metrics) -->
        <div class="kpi-grid">
          <!-- 1. Revenue -->
          <div class="kpi-card glass-panel highlight-blue">
            <div class="kpi-top">
              <span class="kpi-label">Sales Revenue</span>
              <span class="kpi-icon">💰</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.totalRevenue | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="badge-sub">Period Total</span>
              <span class="meta-desc">Invoiced Sales</span>
            </div>
          </div>

          <!-- 2. Purchases -->
          <div class="kpi-card glass-panel highlight-purple">
            <div class="kpi-top">
              <span class="kpi-label">Procurement Spend</span>
              <span class="kpi-icon">🛒</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.totalPurchases | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="badge-sub">Billed Purchases</span>
              <span class="meta-desc">Input Inventory</span>
            </div>
          </div>

          <!-- 3. Gross Profit & Margin -->
          <div class="kpi-card glass-panel" [class.highlight-green]="d.kpis.grossProfit >= 0" [class.highlight-red]="d.kpis.grossProfit < 0">
            <div class="kpi-top">
              <span class="kpi-label">Gross Margin</span>
              <span class="kpi-icon">📈</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.grossProfit | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="kpi-pill" [class.pill-positive]="d.kpis.grossProfitMarginPercent >= 0" [class.pill-negative]="d.kpis.grossProfitMarginPercent < 0">
                {{ d.kpis.grossProfitMarginPercent }}% Margin
              </span>
              <span class="meta-desc">Gross Profit</span>
            </div>
          </div>

          <!-- 4. Stock Valuation -->
          <div class="kpi-card glass-panel highlight-cyan">
            <div class="kpi-top">
              <span class="kpi-label">Inventory Valuation</span>
              <span class="kpi-icon">📦</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.stockValuation | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="badge-sub">Active Stock</span>
              <span class="meta-desc">Weighted Avg Cost</span>
            </div>
          </div>

          <!-- 5. Receivables -->
          <div class="kpi-card glass-panel highlight-amber">
            <div class="kpi-top">
              <span class="kpi-label">Receivables Outstanding</span>
              <span class="kpi-icon">⏳</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.totalReceivables | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="overdue-tag">Overdue: ₹{{ d.kpis.overdueReceivables | number:'1.2-2' }}</span>
              <span class="meta-desc">Debtors</span>
            </div>
          </div>

          <!-- 6. Payables -->
          <div class="kpi-card glass-panel highlight-orange">
            <div class="kpi-top">
              <span class="kpi-label">Payables Outstanding</span>
              <span class="kpi-icon">💳</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.totalPayables | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="overdue-tag">Overdue: ₹{{ d.kpis.overduePayables | number:'1.2-2' }}</span>
              <span class="meta-desc">Creditors</span>
            </div>
          </div>

          <!-- 7. Operating Expenses -->
          <div class="kpi-card glass-panel highlight-rose">
            <div class="kpi-top">
              <span class="kpi-label">Operating Expenses</span>
              <span class="kpi-icon">📉</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.totalExpenses | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="badge-sub">Approved OPEX</span>
              <span class="meta-desc">Cash Outflows</span>
            </div>
          </div>

          <!-- 8. Net Cash Flow -->
          <div class="kpi-card glass-panel" [class.highlight-green]="d.kpis.netCashFlow >= 0" [class.highlight-amber]="d.kpis.netCashFlow < 0">
            <div class="kpi-top">
              <span class="kpi-label">Net Operating Cash Flow</span>
              <span class="kpi-icon">💵</span>
            </div>
            <div class="kpi-value">₹{{ d.kpis.netCashFlow | number:'1.2-2' }}</div>
            <div class="kpi-meta">
              <span class="badge-sub">Inflow - Outflow</span>
              <span class="meta-desc">Treasury Position</span>
            </div>
          </div>
        </div>

        <!-- Analytics & Trajectory Grid -->
        <div class="analytics-grid">
          <!-- Monthly Trajectory Comparison Widget -->
          <div class="trajectory-card glass-panel">
            <div class="widget-header">
              <div>
                <h2 class="widget-title">6-Month Business Trajectory</h2>
                <span class="widget-subtitle">Monthly Sales Revenue vs Procurement Spend</span>
              </div>
              <div class="legend-row">
                <span class="legend-item"><span class="legend-color legend-blue"></span> Sales</span>
                <span class="legend-item"><span class="legend-color legend-purple"></span> Spend</span>
              </div>
            </div>

            <div class="bars-container">
              @for (trend of d.monthlyTrends; track trend.month) {
                <div class="month-column">
                  <div class="bars-pair">
                    <div 
                      class="bar bar-sales" 
                      [style.height.%]="getBarHeight(trend.salesRevenue)"
                      [title]="'Sales: ₹' + trend.salesRevenue">
                    </div>
                    <div 
                      class="bar bar-spend" 
                      [style.height.%]="getBarHeight(trend.purchaseSpend)"
                      [title]="'Purchases: ₹' + trend.purchaseSpend">
                    </div>
                  </div>
                  <span class="month-label">{{ trend.month }}</span>
                </div>
              } @empty {
                <div class="empty-state">No trend history available.</div>
              }
            </div>
          </div>

          <!-- Top Revenue Products & Top Customers -->
          <div class="side-widgets-column">
            <!-- Top Products -->
            <div class="ranking-card glass-panel">
              <div class="widget-header">
                <h2 class="widget-title">Top Products by Revenue</h2>
                <a routerLink="/reports" class="widget-link">View All</a>
              </div>
              <div class="ranking-list">
                @for (prod of d.topProducts; track prod.productId; let idx = $index) {
                  <div class="ranking-item">
                    <div class="rank-badge">{{ idx + 1 }}</div>
                    <div class="rank-info">
                      <div class="rank-name">{{ prod.productName }}</div>
                      <div class="rank-code">{{ prod.productCode }} • {{ prod.quantitySold }} {{ prod.unitCode }}</div>
                    </div>
                    <div class="rank-amount">₹{{ prod.revenue | number:'1.2-2' }}</div>
                  </div>
                } @empty {
                  <p class="empty-hint">No product sales recorded in this period.</p>
                }
              </div>
            </div>

            <!-- Top Customers -->
            <div class="ranking-card glass-panel">
              <div class="widget-header">
                <h2 class="widget-title">Top Clients by Billing</h2>
                <a routerLink="/parties" class="widget-link">Parties Directory</a>
              </div>
              <div class="ranking-list">
                @for (cust of d.topCustomers; track cust.customerId; let idx = $index) {
                  <div class="ranking-item">
                    <div class="rank-badge">{{ idx + 1 }}</div>
                    <div class="rank-info">
                      <div class="rank-name">{{ cust.customerName }}</div>
                      <div class="rank-code">{{ cust.invoicesCount }} Invoice(s)</div>
                    </div>
                    <div class="rank-amount">₹{{ cust.totalBilled | number:'1.2-2' }}</div>
                  </div>
                } @empty {
                  <p class="empty-hint">No customer billing recorded in this period.</p>
                }
              </div>
            </div>
          </div>
        </div>

        <!-- Inventory Watchlist / Urgent Low Stock Alerts -->
        <div class="watchlist-card glass-panel">
          <div class="widget-header">
            <div>
              <h2 class="widget-title">⚠️ Inventory Watchlist (Low Stock & Reorder Triggers)</h2>
              <span class="widget-subtitle">Products needing replenishment based on safety thresholds</span>
            </div>
            <a routerLink="/reports" class="btn btn-sm btn-secondary">Full Stock Valuation</a>
          </div>

          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Product Code</th>
                  <th>Product Description</th>
                  <th>Current Stock</th>
                  <th>Reorder Level</th>
                  <th>Deficit / Shortage</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                @for (alert of d.lowStockAlerts; track alert.productId) {
                  <tr>
                    <td><strong>{{ alert.productCode }}</strong></td>
                    <td>{{ alert.productName }}</td>
                    <td>
                      <span class="stock-badge" [class.badge-zero]="alert.currentStock <= 0">
                        {{ alert.currentStock }} {{ alert.unitCode }}
                      </span>
                    </td>
                    <td>{{ alert.reorderLevel }} {{ alert.unitCode }}</td>
                    <td>
                      <span class="shortage-text">-{{ alert.shortage }} {{ alert.unitCode }}</span>
                    </td>
                    <td>
                      <a routerLink="/procurement/orders/new" class="btn btn-sm btn-primary">
                        + Raise PO
                      </a>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="6" class="text-center py-4 text-muted">
                      ✅ All inventory items are currently above safety replenishment thresholds.
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
        }
      }
    </div>
  `,
  styles: [`
    .dashboard-page {
      padding: 32px;
      display: flex;
      flex-direction: column;
      gap: 24px;
    }

    .executive-header {
      padding: 28px 32px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 20px;
      background: radial-gradient(circle at top right, rgba(99, 102, 241, 0.12) 0%, transparent 60%), var(--bg-card);
      border: 1px solid rgba(255, 255, 255, 0.1);
    }

    .tenant-badge-row {
      display: flex;
      align-items: center;
      gap: 10px;
      margin-bottom: 8px;
    }

    .tenant-code-badge {
      font-size: 0.75rem;
      font-family: var(--font-mono);
      padding: 2px 8px;
      background: rgba(255, 255, 255, 0.06);
      border-radius: 4px;
      color: var(--text-muted);
    }

    .header-title {
      font-size: 1.875rem;
      font-weight: 800;
      color: var(--text-main);
      margin: 0 0 6px 0;
      letter-spacing: -0.02em;
    }

    .header-subtitle {
      font-size: 0.9375rem;
      color: var(--text-muted);
      margin: 0;
    }

    .header-actions {
      display: flex;
      align-items: center;
      gap: 16px;
      flex-wrap: wrap;
    }

    .period-selector {
      display: flex;
      background: rgba(0, 0, 0, 0.3);
      padding: 4px;
      border-radius: var(--radius-md);
      border: 1px solid var(--border-color);
      gap: 4px;
    }

    .period-btn {
      background: transparent;
      border: none;
      color: var(--text-muted);
      padding: 6px 14px;
      border-radius: var(--radius-sm);
      font-size: 0.8125rem;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.2s ease;
    }

    .period-btn:hover {
      color: var(--text-main);
    }

    .period-btn.active {
      background: var(--primary);
      color: #fff;
    }

    .quick-actions-bar {
      padding: 14px 24px;
      display: flex;
      align-items: center;
      gap: 16px;
      flex-wrap: wrap;
    }

    .quick-actions-title {
      font-size: 0.8125rem;
      font-weight: 700;
      color: var(--text-muted);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .quick-actions-links {
      display: flex;
      align-items: center;
      gap: 10px;
      flex-wrap: wrap;
    }

    .quick-action-pill {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 6px 14px;
      background: rgba(255, 255, 255, 0.05);
      border: 1px solid var(--border-color);
      border-radius: 9999px;
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--text-main);
      text-decoration: none;
      transition: all 0.2s ease;
    }

    .quick-action-pill:hover {
      background: rgba(99, 102, 241, 0.15);
      border-color: var(--primary);
      color: #fff;
      transform: translateY(-1px);
    }

    .kpi-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 18px;
    }

    .kpi-card {
      padding: 22px;
      display: flex;
      flex-direction: column;
      gap: 10px;
      border-radius: var(--radius-lg);
      transition: transform 0.2s ease, box-shadow 0.2s ease;
    }

    .kpi-card:hover {
      transform: translateY(-2px);
      box-shadow: 0 8px 24px rgba(0, 0, 0, 0.2);
    }

    .kpi-top {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .kpi-label {
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: var(--text-muted);
    }

    .kpi-icon {
      font-size: 1.35rem;
    }

    .kpi-value {
      font-size: 1.625rem;
      font-weight: 800;
      color: var(--text-main);
      letter-spacing: -0.02em;
    }

    .kpi-meta {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 0.75rem;
      color: var(--text-muted);
      border-top: 1px solid rgba(255, 255, 255, 0.06);
      padding-top: 8px;
    }

    .badge-sub {
      background: rgba(255, 255, 255, 0.08);
      padding: 2px 6px;
      border-radius: 4px;
      font-weight: 600;
    }

    .kpi-pill {
      padding: 2px 8px;
      border-radius: 12px;
      font-weight: 700;
      font-size: 0.75rem;
    }

    .pill-positive {
      background: rgba(16, 185, 129, 0.15);
      color: #10b981;
      border: 1px solid rgba(16, 185, 129, 0.3);
    }

    .pill-negative {
      background: rgba(239, 68, 68, 0.15);
      color: #ef4444;
      border: 1px solid rgba(239, 68, 68, 0.3);
    }

    .overdue-tag {
      color: #f59e0b;
      font-weight: 600;
    }

    .highlight-blue { border-left: 4px solid #3b82f6; }
    .highlight-purple { border-left: 4px solid #8b5cf6; }
    .highlight-green { border-left: 4px solid #10b981; }
    .highlight-red { border-left: 4px solid #ef4444; }
    .highlight-cyan { border-left: 4px solid #06b6d4; }
    .highlight-amber { border-left: 4px solid #f59e0b; }
    .highlight-orange { border-left: 4px solid #f97316; }
    .highlight-rose { border-left: 4px solid #f43f5e; }

    .analytics-grid {
      display: grid;
      grid-template-columns: 2fr 1fr;
      gap: 24px;
    }

    @media (max-width: 1024px) {
      .analytics-grid {
        grid-template-columns: 1fr;
      }
    }

    .trajectory-card {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .widget-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      flex-wrap: wrap;
    }

    .widget-title {
      font-size: 1.125rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0;
    }

    .widget-subtitle {
      font-size: 0.8125rem;
      color: var(--text-muted);
    }

    .legend-row {
      display: flex;
      gap: 14px;
      align-items: center;
    }

    .legend-item {
      display: flex;
      align-items: center;
      gap: 6px;
      font-size: 0.8125rem;
      color: var(--text-muted);
    }

    .legend-color {
      width: 10px;
      height: 10px;
      border-radius: 2px;
    }

    .legend-blue { background: #3b82f6; }
    .legend-purple { background: #8b5cf6; }

    .bars-container {
      display: flex;
      justify-content: space-around;
      align-items: flex-end;
      height: 240px;
      padding: 20px 0 10px 0;
      border-bottom: 1px solid var(--border-color);
      gap: 12px;
    }

    .month-column {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      flex: 1;
      height: 100%;
    }

    .bars-pair {
      display: flex;
      align-items: flex-end;
      gap: 6px;
      width: 100%;
      height: 100%;
      justify-content: center;
    }

    .bar {
      width: 18px;
      border-radius: 4px 4px 0 0;
      transition: height 0.5s ease;
      min-height: 4px;
    }

    .bar-sales {
      background: linear-gradient(180deg, #60a5fa 0%, #2563eb 100%);
    }

    .bar-spend {
      background: linear-gradient(180deg, #c084fc 0%, #7c3aed 100%);
    }

    .month-label {
      font-size: 0.75rem;
      color: var(--text-muted);
      font-weight: 600;
    }

    .side-widgets-column {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .ranking-card {
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 14px;
    }

    .widget-link {
      font-size: 0.8125rem;
      color: var(--primary);
      text-decoration: none;
      font-weight: 600;
    }

    .widget-link:hover {
      text-decoration: underline;
    }

    .ranking-list {
      display: flex;
      flex-direction: column;
      gap: 10px;
    }

    .ranking-item {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 8px 10px;
      background: rgba(255, 255, 255, 0.03);
      border-radius: var(--radius-sm);
    }

    .rank-badge {
      width: 24px;
      height: 24px;
      display: flex;
      align-items: center;
      justify-content: center;
      background: rgba(255, 255, 255, 0.08);
      border-radius: 50%;
      font-size: 0.75rem;
      font-weight: 700;
      color: var(--text-main);
    }

    .rank-info {
      flex: 1;
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .rank-name {
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--text-main);
    }

    .rank-code {
      font-size: 0.6875rem;
      color: var(--text-muted);
    }

    .rank-amount {
      font-size: 0.875rem;
      font-weight: 700;
      color: var(--text-main);
    }

    .watchlist-card {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 16px;
    }

    .stock-badge {
      font-weight: 700;
      color: #f59e0b;
    }

    .badge-zero {
      color: #ef4444;
    }

    .shortage-text {
      color: #ef4444;
      font-weight: 700;
    }

    .loading-state {
      padding: 48px;
      text-align: center;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 16px;
      color: var(--text-muted);
    }

    .spinner {
      width: 36px;
      height: 36px;
      border: 3px solid rgba(255, 255, 255, 0.1);
      border-top-color: var(--primary);
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }

    @keyframes spin {
      to { transform: rotate(360deg); }
    }

    .error-banner {
      padding: 16px 20px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      background: rgba(239, 68, 68, 0.1);
      border: 1px solid rgba(239, 68, 68, 0.3);
      color: #ef4444;
    }

    .empty-hint {
      color: var(--text-muted);
      font-size: 0.8125rem;
      margin: 0;
    }
  `]
})
export class DashboardComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly reportsService = inject(ReportsService);

  readonly user = this.authService.currentUser;
  readonly dashboard = signal<OwnerDashboard | null>(null);
  readonly loading = signal<boolean>(true);
  readonly error = signal<string | null>(null);
  readonly selectedPeriod = signal<string>('30d');

  readonly periods = [
    { id: '7d', label: 'Last 7 Days' },
    { id: '30d', label: 'Last 30 Days' },
    { id: 'month', label: 'This Month' },
    { id: 'quarter', label: 'This Quarter' },
    { id: 'year', label: 'This Year' },
    { id: 'all', label: 'All Time' }
  ];

  ngOnInit(): void {
    this.loadDashboard();
  }

  onPeriodChange(period: string): void {
    this.selectedPeriod.set(period);
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.error.set(null);

    this.reportsService.getOwnerDashboard(this.selectedPeriod()).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.dashboard.set(res.data);
        } else {
          this.error.set(res.errors?.[0]?.message || 'Failed to retrieve executive dashboard.');
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.error?.message || 'Unable to connect to reporting services.');
        this.loading.set(false);
      }
    });
  }

  getBarHeight(value: number): number {
    const d = this.dashboard();
    if (!d || !d.monthlyTrends || d.monthlyTrends.length === 0) return 5;

    let maxVal = 1;
    for (const t of d.monthlyTrends) {
      if (t.salesRevenue > maxVal) maxVal = t.salesRevenue;
      if (t.purchaseSpend > maxVal) maxVal = t.purchaseSpend;
    }

    const pct = Math.round((value / maxVal) * 100);
    return Math.max(5, Math.min(100, pct));
  }
}
