import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InventoryService } from '../../core/services/inventory.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { StockReconciliationReport } from '../../core/models/inventory.models';
import { Warehouse } from '../../core/models/master-data.models';

@Component({
  selector: 'app-reconciliation',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Inventory Reconciliation Report</h1>
          <p class="page-subtitle">Point-in-time reconstructed movement breakdown proving mathematical integrity of the stock ledger</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-outline" (click)="exportCsv()" id="btn-export-reconciliation">
            📥 Export CSV
          </button>
        </div>
      </div>

      <!-- Filters & Formula Strip -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <div class="form-item">
            <label>Godown / Warehouse</label>
            <select class="form-control" [(ngModel)]="selectedWarehouseId" (change)="loadReport()" id="select-recon-warehouse">
              <option [ngValue]="null">All Warehouses / Godowns</option>
              <option *ngFor="let wh of warehouses()" [ngValue]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
            </select>
          </div>

          <div class="form-item">
            <label>As Of Date</label>
            <input type="date" class="form-control" [(ngModel)]="asOfDate" (change)="loadReport()" id="input-recon-date" />
          </div>

          <div class="form-item align-end">
            <button class="btn btn-primary" (click)="loadReport()" id="btn-fetch-recon">
              Generate Reconciliation
            </button>
          </div>
        </div>
      </div>

      <!-- Formula Integrity Banner -->
      <div class="glass-panel formula-banner">
        <span class="formula-icon">📐</span>
        <div class="formula-text">
          <strong>Reconciliation Mathematical Proof:</strong>
          <span>Calculated Stock = Opening + Purchase Receipts + Transfers In − Transfers Out ± Adjustments − Sales Issues + Returns</span>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
      </div>

      <!-- Loading State -->
      <div *ngIf="isLoading()" class="glass-panel loading-state">
        <div class="spinner"></div>
        <p>Reconciling ledger transactions across all historical stock movements...</p>
      </div>

      <!-- Report Card -->
      <div *ngIf="!isLoading() && report()" class="recon-content">
        <!-- Summary Cards -->
        <div class="metrics-grid">
          <div class="metric-card glass-panel">
            <div class="metric-icon">📊</div>
            <div class="metric-content">
              <span class="metric-label">Reconciled Items</span>
              <span class="metric-value">{{ report()?.items?.length || 0 }}</span>
            </div>
          </div>
          <div class="metric-card glass-panel">
            <div class="metric-icon">📅</div>
            <div class="metric-content">
              <span class="metric-label">Cutoff Timestamp</span>
              <span class="metric-value font-mono">{{ report()?.asOfDate | date:'yyyy-MM-dd' }}</span>
            </div>
          </div>
          <div class="metric-card glass-panel">
            <div class="metric-icon">💰</div>
            <div class="metric-content">
              <span class="metric-label">Total Inventory Valuation</span>
              <span class="metric-value highlight font-mono">₹{{ report()?.totalInventoryValuation | number:'1.2-2' }}</span>
            </div>
          </div>
        </div>

        <!-- Breakdown Table -->
        <div class="glass-panel table-wrapper">
          <table class="data-table" id="table-reconciliation">
            <thead>
              <tr>
                <th>Item Code</th>
                <th>Product / Polymer</th>
                <th>Godown</th>
                <th style="text-align: right;">Opening</th>
                <th style="text-align: right;">Receipts (+)</th>
                <th style="text-align: right;">Trf In (+)</th>
                <th style="text-align: right;">Trf Out (−)</th>
                <th style="text-align: right;">Adjust (±)</th>
                <th style="text-align: right;">Sales (−)</th>
                <th style="text-align: right;">Calculated Stock</th>
                <th style="text-align: right;">Valuation</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of report()?.items" [id]="'recon-row-' + row.productId + '-' + row.warehouseId">
                <td class="font-mono text-accent">{{ row.productCode }}</td>
                <td class="font-bold text-light">{{ row.productName }}</td>
                <td><span class="badge badge-warehouse">{{ row.warehouseName }}</span></td>
                <td style="text-align: right;" class="font-mono text-muted">{{ row.openingBalance | number:'1.2-2' }}</td>
                <td style="text-align: right;" class="font-mono text-success">+{{ row.purchaseReceipts | number:'1.2-2' }}</td>
                <td style="text-align: right;" class="font-mono text-info">+{{ row.transfersIn | number:'1.2-2' }}</td>
                <td style="text-align: right;" class="font-mono text-warning">−{{ row.transfersOut | number:'1.2-2' }}</td>
                <td style="text-align: right;" class="font-mono" [class.text-success]="row.adjustments > 0" [class.text-danger]="row.adjustments < 0">
                  {{ row.adjustments > 0 ? '+' : '' }}{{ row.adjustments | number:'1.2-2' }}
                </td>
                <td style="text-align: right;" class="font-mono text-danger">−{{ row.salesIssues | number:'1.2-2' }}</td>
                <td style="text-align: right;" class="font-mono font-bold text-light">
                  <span class="calculated-stock-badge">
                    {{ row.calculatedStock | number:'1.2-2' }} {{ row.unitCode }}
                  </span>
                </td>
                <td style="text-align: right;" class="font-mono font-bold text-accent">
                  ₹{{ row.valuation | number:'1.2-2' }}
                </td>
              </tr>
              <tr *ngIf="!report()?.items || report()?.items?.length === 0">
                <td colspan="11" class="empty-state">
                  <span class="empty-icon">📊</span>
                  <p>No inventory movements recorded up to this cutoff date.</p>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      padding: 24px;
      max-width: 1400px;
      margin: 0 auto;
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 24px;
      gap: 16px;
      flex-wrap: wrap;
    }
    .page-title {
      font-size: 26px;
      font-weight: 700;
      color: #f8fafc;
      margin: 0 0 6px 0;
      letter-spacing: -0.5px;
    }
    .page-subtitle {
      color: #94a3b8;
      font-size: 14px;
      margin: 0;
    }
    .filter-toolbar {
      padding: 16px 20px;
      border-radius: 12px;
      margin-bottom: 16px;
      background: rgba(30, 41, 59, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.08);
    }
    .filter-group {
      display: flex;
      gap: 16px;
      align-items: flex-end;
      flex-wrap: wrap;
    }
    .form-item {
      display: flex;
      flex-direction: column;
      gap: 6px;
      min-width: 200px;
    }
    .form-item.align-end {
      justify-content: flex-end;
    }
    .form-item label {
      font-size: 12px;
      font-weight: 600;
      color: #94a3b8;
      text-transform: uppercase;
      letter-spacing: 0.5px;
    }
    .form-control {
      background: rgba(15, 23, 42, 0.8);
      border: 1px solid rgba(255, 255, 255, 0.12);
      color: #f8fafc;
      border-radius: 8px;
      padding: 8px 14px;
      font-size: 14px;
      outline: none;
    }
    .formula-banner {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 12px 18px;
      border-radius: 10px;
      background: rgba(15, 23, 42, 0.6);
      border: 1px solid rgba(56, 189, 248, 0.2);
      margin-bottom: 24px;
      color: #cbd5e1;
      font-size: 13px;
    }
    .formula-icon {
      font-size: 20px;
    }
    .formula-text strong {
      color: #38bdf8;
      margin-right: 8px;
    }
    .metrics-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 16px;
      margin-bottom: 24px;
    }
    .metric-card {
      display: flex;
      align-items: center;
      gap: 16px;
      padding: 16px 20px;
      border-radius: 12px;
      background: rgba(30, 41, 59, 0.7);
      border: 1px solid rgba(255, 255, 255, 0.08);
    }
    .metric-icon {
      font-size: 28px;
    }
    .metric-content {
      display: flex;
      flex-direction: column;
    }
    .metric-label {
      font-size: 12px;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      color: #94a3b8;
      font-weight: 600;
    }
    .metric-value {
      font-size: 20px;
      font-weight: 700;
      color: #f1f5f9;
    }
    .metric-value.highlight {
      color: #38bdf8;
    }
    .table-wrapper {
      background: rgba(30, 41, 59, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.08);
      border-radius: 12px;
      overflow-x: auto;
    }
    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 12px;
    }
    .data-table th {
      padding: 12px 14px;
      background: rgba(15, 23, 42, 0.8);
      color: #94a3b8;
      font-weight: 600;
      text-transform: uppercase;
      font-size: 11px;
      letter-spacing: 0.5px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.08);
    }
    .data-table td {
      padding: 12px 14px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.05);
      color: #cbd5e1;
    }
    .data-table tr:hover td {
      background: rgba(255, 255, 255, 0.02);
    }
    .calculated-stock-badge {
      background: rgba(15, 23, 42, 0.8);
      padding: 4px 8px;
      border-radius: 6px;
      border: 1px solid rgba(255, 255, 255, 0.1);
    }
    .badge {
      display: inline-block;
      padding: 3px 6px;
      border-radius: 4px;
      font-size: 11px;
      font-weight: 600;
    }
    .badge-warehouse {
      background: rgba(99, 102, 241, 0.15);
      color: #818cf8;
      border: 1px solid rgba(99, 102, 241, 0.3);
    }
    .font-mono { font-family: 'JetBrains Mono', monospace; }
    .font-bold { font-weight: 600; }
    .text-light { color: #f8fafc; }
    .text-muted { color: #64748b; }
    .text-accent { color: #38bdf8; }
    .text-success { color: #34d399; }
    .text-info { color: #38bdf8; }
    .text-warning { color: #fb923c; }
    .text-danger { color: #f87171; }
    .btn {
      padding: 8px 16px;
      border-radius: 8px;
      font-size: 13px;
      font-weight: 600;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      transition: all 0.2s ease;
      border: none;
    }
    .btn-primary {
      background: linear-gradient(135deg, #0284c7 0%, #2563eb 100%);
      color: #fff;
    }
    .btn-outline {
      background: transparent;
      color: #cbd5e1;
      border: 1px solid rgba(255, 255, 255, 0.15);
    }
    .loading-state, .empty-state {
      text-align: center;
      padding: 48px 16px;
      color: #94a3b8;
    }
    .spinner {
      width: 32px;
      height: 32px;
      border: 3px solid rgba(56, 189, 248, 0.2);
      border-top-color: #38bdf8;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
      margin: 0 auto 12px auto;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
    .alert {
      padding: 12px 16px;
      border-radius: 8px;
      font-size: 13px;
    }
    .alert-danger {
      background: rgba(239, 68, 68, 0.15);
      color: #fca5a5;
      border: 1px solid rgba(239, 68, 68, 0.3);
    }
  `]
})
export class ReconciliationComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly masterDataService = inject(MasterDataService);

  readonly report = signal<StockReconciliationReport | null>(null);
  readonly warehouses = signal<Warehouse[]>([]);

  readonly isLoading = signal(false);
  readonly errorMessage = signal('');

  selectedWarehouseId: string | null = null;
  asOfDate = new Date().toISOString().substring(0, 10);

  ngOnInit(): void {
    this.loadLookups();
    this.loadReport();
  }

  loadLookups(): void {
    this.masterDataService.getWarehouses(undefined, true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.warehouses.set(res.data);
        }
      }
    });
  }

  loadReport(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getReconciliationReport(
      this.selectedWarehouseId || undefined,
      this.asOfDate || undefined
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.report.set(res.data);
        } else {
          this.report.set(null);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to generate reconciliation report.');
      }
    });
  }

  exportCsv(): void {
    const items = this.report()?.items;
    if (!items || items.length === 0) return;

    const headers = [
      'Item Code',
      'Product Name',
      'Warehouse',
      'Unit',
      'Opening Balance',
      'Purchase Receipts',
      'Transfers In',
      'Transfers Out',
      'Adjustments',
      'Sales Issues',
      'Calculated Stock',
      'Valuation'
    ];

    const rows = items.map(i => [
      `"${i.productCode}"`,
      `"${i.productName}"`,
      `"${i.warehouseName}"`,
      `"${i.unitCode}"`,
      i.openingBalance,
      i.purchaseReceipts,
      i.transfersIn,
      i.transfersOut,
      i.adjustments,
      i.salesIssues,
      i.calculatedStock,
      i.valuation
    ]);

    const csvContent = 'data:text/csv;charset=utf-8,' + [headers.join(','), ...rows.map(e => e.join(','))].join('\n');
    const encodedUri = encodeURI(csvContent);
    const link = document.createElement('a');
    link.setAttribute('href', encodedUri);
    link.setAttribute('download', `stock_reconciliation_${this.asOfDate}.csv`);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }
}
