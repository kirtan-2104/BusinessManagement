import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { InventoryService } from '../../core/services/inventory.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { StockLedgerReport, StockLedgerEntry, MovementType } from '../../core/models/inventory.models';
import { Warehouse, Product } from '../../core/models/master-data.models';

@Component({
  selector: 'app-stock-ledger',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Authoritative Stock Ledger Drilldown</h1>
          <p class="page-subtitle">Sequential chronological movement journal with immutable running balance reconstruction</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-outline" (click)="goBack()">
            ← Back to Stock Catalog
          </button>
        </div>
      </div>

      <!-- Selector Bar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <div class="form-item">
            <label>Warehouse / Godown</label>
            <select class="form-control" [(ngModel)]="selectedWarehouseId" (change)="loadLedger()" id="select-ledger-warehouse">
              <option value="">Select Godown</option>
              <option *ngFor="let wh of warehouses()" [value]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
            </select>
          </div>

          <div class="form-item">
            <label>Polymer / Product</label>
            <select class="form-control" [(ngModel)]="selectedProductId" (change)="loadLedger()" id="select-ledger-product">
              <option value="">Select Polymer Item</option>
              <option *ngFor="let p of products()" [value]="p.id">{{ p.code }} - {{ p.name }}</option>
            </select>
          </div>

          <div class="form-item">
            <label>From Date</label>
            <input type="date" class="form-control" [(ngModel)]="fromDate" (change)="loadLedger()" id="input-ledger-from-date" />
          </div>

          <div class="form-item">
            <label>To Date</label>
            <input type="date" class="form-control" [(ngModel)]="toDate" (change)="loadLedger()" id="input-ledger-to-date" />
          </div>

          <div class="form-item align-end">
            <button class="btn btn-primary" (click)="loadLedger()" id="btn-fetch-ledger">
              Generate Ledger
            </button>
          </div>
        </div>
      </div>

      <!-- Error / Alert -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
      </div>

      <!-- Loading State -->
      <div *ngIf="isLoading()" class="glass-panel loading-state">
        <div class="spinner"></div>
        <p>Reconstructing running balances from stock movement events...</p>
      </div>

      <!-- Report Card & Content -->
      <div *ngIf="!isLoading() && ledgerReport()" class="ledger-content">
        <!-- Balance Summary Header Card -->
        <div class="glass-panel balance-summary-card">
          <div class="summary-col">
            <span class="sub-title">Product Code & Name</span>
            <div class="main-val">{{ ledgerReport()?.productCode }} - {{ ledgerReport()?.productName }}</div>
            <span class="badge badge-uom">Base Unit: {{ ledgerReport()?.unitCode }}</span>
          </div>

          <div class="summary-col">
            <span class="sub-title">Storage Godown</span>
            <div class="main-val">{{ ledgerReport()?.warehouseName }}</div>
          </div>

          <div class="summary-col text-right">
            <span class="sub-title">Opening Balance</span>
            <div class="balance-num font-mono">
              {{ ledgerReport()?.openingBalance | number:'1.2-2' }} <small>{{ ledgerReport()?.unitCode }}</small>
            </div>
          </div>

          <div class="summary-col text-right">
            <span class="sub-title">Closing Balance</span>
            <div class="balance-num font-mono highlight">
              {{ ledgerReport()?.closingBalance | number:'1.2-2' }} <small>{{ ledgerReport()?.unitCode }}</small>
            </div>
          </div>
        </div>

        <!-- Chronological Ledger Table -->
        <div class="glass-panel table-wrapper">
          <table class="data-table" id="table-stock-ledger">
            <thead>
              <tr>
                <th>Date & Time</th>
                <th>Movement Type</th>
                <th>Reference Doc</th>
                <th>Batch / Lot</th>
                <th style="text-align: right;">Quantity In / Out</th>
                <th style="text-align: right;">Bags</th>
                <th style="text-align: right;">Running Balance</th>
                <th>Notes / Creator</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of ledgerReport()?.entries" [id]="'ledger-entry-' + row.id">
                <td class="font-mono text-muted">{{ row.movementDate | date:'yyyy-MM-dd HH:mm' }}</td>
                <td>
                  <span class="badge" [ngClass]="getMovementBadgeClass(row.movementType)">
                    {{ row.movementTypeName }}
                  </span>
                </td>
                <td>
                  <span class="font-mono text-accent">{{ row.referenceType }}: {{ row.referenceNumber }}</span>
                </td>
                <td class="font-mono text-muted">
                  {{ row.batchNumber || '—' }}
                </td>
                <td style="text-align: right;">
                  <span class="qty-pill" [class.qty-in]="row.quantity > 0" [class.qty-out]="row.quantity < 0">
                    {{ (row.quantity > 0 ? '+' : '') }}{{ row.quantity | number:'1.2-2' }} {{ row.unitCode }}
                  </span>
                </td>
                <td style="text-align: right;">
                  <span *ngIf="row.secondaryQuantity !== null && row.secondaryQuantity !== undefined" class="badge badge-bags">
                    {{ (row.secondaryQuantity > 0 ? '+' : '') }}{{ row.secondaryQuantity | number:'1.0-2' }} {{ row.secondaryUnitCode || 'BAG' }}
                  </span>
                  <span *ngIf="row.secondaryQuantity === null || row.secondaryQuantity === undefined" class="text-muted">—</span>
                </td>
                <td style="text-align: right;">
                  <span class="running-balance font-mono">
                    {{ row.runningBalance | number:'1.2-2' }} {{ row.unitCode }}
                  </span>
                </td>
                <td>
                  <span class="text-light text-sm">{{ row.notes || '—' }}</span>
                  <span class="text-muted text-xs block">by {{ row.createdBy }}</span>
                </td>
              </tr>
              <tr *ngIf="!ledgerReport()?.entries || ledgerReport()?.entries?.length === 0">
                <td colspan="8" class="empty-state">
                  <span class="empty-icon">📖</span>
                  <p>No stock movement entries recorded within this date range.</p>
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
      margin-bottom: 24px;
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
      min-width: 180px;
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
    .form-control:focus {
      border-color: #38bdf8;
      box-shadow: 0 0 0 2px rgba(56, 189, 248, 0.2);
    }
    .balance-summary-card {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 20px;
      padding: 20px 24px;
      border-radius: 12px;
      background: rgba(30, 41, 59, 0.7);
      border: 1px solid rgba(255, 255, 255, 0.08);
      margin-bottom: 24px;
    }
    .summary-col {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .summary-col.text-right {
      text-align: right;
    }
    .sub-title {
      font-size: 12px;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      color: #94a3b8;
      font-weight: 600;
    }
    .main-val {
      font-size: 18px;
      font-weight: 700;
      color: #f8fafc;
    }
    .balance-num {
      font-size: 24px;
      font-weight: 700;
      color: #f1f5f9;
    }
    .balance-num.highlight {
      color: #38bdf8;
    }
    .balance-num small {
      font-size: 14px;
      color: #94a3b8;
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
      font-size: 13px;
    }
    .data-table th {
      padding: 12px 16px;
      background: rgba(15, 23, 42, 0.8);
      color: #94a3b8;
      font-weight: 600;
      text-transform: uppercase;
      font-size: 11px;
      letter-spacing: 0.5px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.08);
    }
    .data-table td {
      padding: 14px 16px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.05);
      color: #cbd5e1;
    }
    .data-table tr:hover td {
      background: rgba(255, 255, 255, 0.02);
    }
    .badge {
      display: inline-block;
      padding: 4px 8px;
      border-radius: 6px;
      font-size: 11px;
      font-weight: 600;
    }
    .badge-uom {
      background: rgba(148, 163, 184, 0.15);
      color: #cbd5e1;
      width: fit-content;
      margin-top: 4px;
    }
    .badge-bags {
      background: rgba(234, 179, 8, 0.15);
      color: #facc15;
      border: 1px solid rgba(234, 179, 8, 0.3);
      font-family: 'JetBrains Mono', monospace;
    }
    .badge-receipt {
      background: rgba(34, 197, 94, 0.15);
      color: #4ade80;
      border: 1px solid rgba(34, 197, 94, 0.3);
    }
    .badge-issue {
      background: rgba(239, 68, 68, 0.15);
      color: #f87171;
      border: 1px solid rgba(239, 68, 68, 0.3);
    }
    .badge-transfer-in {
      background: rgba(6, 182, 212, 0.15);
      color: #22d3ee;
      border: 1px solid rgba(6, 182, 212, 0.3);
    }
    .badge-transfer-out {
      background: rgba(249, 115, 22, 0.15);
      color: #fb923c;
      border: 1px solid rgba(249, 115, 22, 0.3);
    }
    .badge-adj {
      background: rgba(168, 85, 247, 0.15);
      color: #c084fc;
      border: 1px solid rgba(168, 85, 247, 0.3);
    }
    .badge-opening {
      background: rgba(56, 189, 248, 0.15);
      color: #38bdf8;
      border: 1px solid rgba(56, 189, 248, 0.3);
    }
    .qty-pill {
      font-family: 'JetBrains Mono', monospace;
      font-weight: 700;
      font-size: 13px;
    }
    .qty-in {
      color: #4ade80;
    }
    .qty-out {
      color: #f87171;
    }
    .running-balance {
      font-weight: 700;
      font-size: 14px;
      color: #f8fafc;
    }
    .font-mono {
      font-family: 'JetBrains Mono', monospace;
    }
    .text-light {
      color: #f8fafc;
    }
    .text-muted {
      color: #64748b;
    }
    .text-accent {
      color: #38bdf8;
    }
    .text-sm {
      font-size: 12px;
    }
    .text-xs {
      font-size: 10px;
    }
    .block {
      display: block;
    }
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
    @keyframes spin {
      to { transform: rotate(360deg); }
    }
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
export class StockLedgerComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly inventoryService = inject(InventoryService);
  private readonly masterDataService = inject(MasterDataService);

  readonly warehouses = signal<Warehouse[]>([]);
  readonly products = signal<Product[]>([]);
  readonly ledgerReport = signal<StockLedgerReport | null>(null);

  readonly isLoading = signal(false);
  readonly errorMessage = signal('');

  selectedWarehouseId = '';
  selectedProductId = '';
  fromDate = '';
  toDate = '';

  ngOnInit(): void {
    this.loadLookups();
  }

  loadLookups(): void {
    this.masterDataService.getWarehouses(undefined, true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.warehouses.set(res.data);
          this.checkQueryParams();
        }
      }
    });

    this.masterDataService.getProducts(undefined, undefined, undefined, true, 1, 100).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.products.set(res.data);
          this.checkQueryParams();
        }
      }
    });
  }

  checkQueryParams(): void {
    this.route.queryParams.subscribe(params => {
      if (params['warehouseId']) {
        this.selectedWarehouseId = params['warehouseId'];
      }
      if (params['productId']) {
        this.selectedProductId = params['productId'];
      }
      if (this.selectedWarehouseId && this.selectedProductId && !this.ledgerReport()) {
        this.loadLedger();
      }
    });
  }

  loadLedger(): void {
    if (!this.selectedWarehouseId || !this.selectedProductId) {
      this.errorMessage.set('Please select both a Warehouse and a Product.');
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getStockLedger(
      this.selectedWarehouseId,
      this.selectedProductId,
      this.fromDate || undefined,
      this.toDate || undefined
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.ledgerReport.set(res.data);
        } else {
          this.ledgerReport.set(null);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to retrieve stock ledger entries.');
      }
    });
  }

  getMovementBadgeClass(type: MovementType): string {
    switch (type) {
      case MovementType.PurchaseReceipt:
        return 'badge-receipt';
      case MovementType.SalesIssue:
        return 'badge-issue';
      case MovementType.TransferIn:
        return 'badge-transfer-in';
      case MovementType.TransferOut:
        return 'badge-transfer-out';
      case MovementType.Adjustment:
        return 'badge-adj';
      case MovementType.OpeningBalance:
        return 'badge-opening';
      default:
        return 'badge-receipt';
    }
  }

  goBack(): void {
    this.router.navigate(['/inventory/stock']);
  }
}
