import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { InventoryService } from '../../core/services/inventory.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { ProductStockSummary, RecordOpeningBalanceRequest } from '../../core/models/inventory.models';
import { Warehouse, Category, Product } from '../../core/models/master-data.models';

@Component({
  selector: 'app-stock-catalog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Stock Catalog & On-Hand Ledger</h1>
          <p class="page-subtitle">Real-time authoritative multi-warehouse balances, dual-unit conversion tracking, and valuation</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canAdjust()" class="btn btn-secondary" (click)="openOpeningBalanceModal()" id="btn-opening-balance">
            <span>+ Opening Stock Balance</span>
          </button>
          <button class="btn btn-primary" (click)="goToTransfers()" id="btn-new-transfer">
            <span>⇄ Inter-Warehouse Transfer</span>
          </button>
        </div>
      </div>

      <!-- KPI Metrics Strip -->
      <div class="metrics-grid">
        <div class="metric-card glass-panel">
          <div class="metric-icon">📦</div>
          <div class="metric-content">
            <span class="metric-label">SKUs in Stock</span>
            <span class="metric-value">{{ totalSkus() }}</span>
          </div>
        </div>
        <div class="metric-card glass-panel">
          <div class="metric-icon">⚖️</div>
          <div class="metric-content">
            <span class="metric-label">Total Stock Weight</span>
            <span class="metric-value">{{ totalWeight() | number:'1.2-2' }} <small>KG</small></span>
          </div>
        </div>
        <div class="metric-card glass-panel">
          <div class="metric-icon">🛍️</div>
          <div class="metric-content">
            <span class="metric-label">Total Bags Count</span>
            <span class="metric-value">{{ totalBags() | number:'1.0-0' }} <small>BAGS</small></span>
          </div>
        </div>
        <div class="metric-card glass-panel">
          <div class="metric-icon">💰</div>
          <div class="metric-content">
            <span class="metric-label">Inventory Valuation</span>
            <span class="metric-value highlight">₹{{ totalValuation() | number:'1.2-2' }}</span>
          </div>
        </div>
      </div>

      <!-- Filters & Search Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="form-control"
            placeholder="Search by polymer name or code..."
            [(ngModel)]="searchQuery"
            (ngModelChange)="onSearchChange()"
            id="input-stock-search"
          />
        </div>

        <div class="filter-group">
          <select class="form-control" [(ngModel)]="selectedWarehouseId" (change)="loadStock()" id="select-warehouse-filter">
            <option [ngValue]="null">All Warehouses / Godowns</option>
            <option *ngFor="let wh of warehouses()" [ngValue]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
          </select>

          <select class="form-control" [(ngModel)]="selectedCategoryId" (change)="loadStock()" id="select-category-filter">
            <option [ngValue]="null">All Categories</option>
            <option *ngFor="let cat of categories()" [ngValue]="cat.id">{{ cat.name }}</option>
          </select>

          <button class="btn btn-outline" (click)="loadStock()" title="Refresh" id="btn-refresh-stock">
            🔄 Refresh
          </button>
        </div>
      </div>

      <!-- Alert -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
      </div>
      <div *ngIf="successMessage()" class="alert alert-success" style="margin-bottom: 20px;">
        {{ successMessage() }}
      </div>

      <!-- Table -->
      <div class="glass-panel table-wrapper">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Calculating live stock ledger balances...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table" id="table-stock-catalog">
          <thead>
            <tr>
              <th>Item Code</th>
              <th>Product / Polymer</th>
              <th>Godown / Warehouse</th>
              <th>Category</th>
              <th style="text-align: right;">On-Hand Qty</th>
              <th style="text-align: right;">Dual Units (Bags)</th>
              <th style="text-align: right;">Unit Cost</th>
              <th style="text-align: right;">Total Valuation</th>
              <th style="text-align: center;">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let item of stockItems()" [id]="'stock-row-' + item.productId + '-' + item.warehouseId">
              <td class="font-mono text-accent">{{ item.productCode }}</td>
              <td>
                <div class="font-bold text-light">{{ item.productName }}</div>
              </td>
              <td>
                <span class="badge badge-warehouse">{{ item.warehouseName }}</span>
                <span *ngIf="item.branchName" class="text-muted text-sm block">({{ item.branchName }})</span>
              </td>
              <td>
                <span class="badge badge-category">{{ item.categoryName || 'General' }}</span>
              </td>
              <td style="text-align: right;">
                <span class="qty-pill" [class.qty-zero]="item.quantity === 0" [class.qty-positive]="item.quantity > 0" [class.qty-negative]="item.quantity < 0">
                  {{ item.quantity | number:'1.2-2' }} {{ item.unitCode }}
                </span>
              </td>
              <td style="text-align: right;">
                <span *ngIf="item.secondaryQuantity !== null && item.secondaryQuantity !== undefined" class="badge badge-bags">
                  {{ item.secondaryQuantity | number:'1.0-2' }} {{ item.secondaryUnitCode || 'BAG' }}
                </span>
                <span *ngIf="item.secondaryQuantity === null || item.secondaryQuantity === undefined" class="text-muted">—</span>
              </td>
              <td style="text-align: right;" class="text-muted font-mono">
                ₹{{ item.purchasePrice | number:'1.2-2' }}
              </td>
              <td style="text-align: right;" class="font-bold font-mono text-success">
                ₹{{ item.totalValuation | number:'1.2-2' }}
              </td>
              <td style="text-align: center;">
                <button
                  class="btn btn-sm btn-outline"
                  (click)="viewLedger(item.warehouseId, item.productId)"
                  [id]="'btn-view-ledger-' + item.productId">
                  📖 Drilldown Ledger
                </button>
              </td>
            </tr>
            <tr *ngIf="stockItems().length === 0">
              <td colspan="9" class="empty-state">
                <span class="empty-icon">📦</span>
                <p>No inventory movements recorded for the selected filter criteria.</p>
                <small class="text-muted">Use Goods Receipts, Opening Stock, or Inter-Warehouse Transfers to record stock.</small>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Opening Balance Modal -->
      <div *ngIf="showOpeningModal()" class="modal-backdrop">
        <div class="modal-card glass-panel" style="max-width: 600px;">
          <div class="modal-header">
            <h3>Record Opening Stock Balance</h3>
            <button class="btn-close" (click)="closeOpeningModal()">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-group">
              <label>Target Warehouse / Godown *</label>
              <select class="form-control" [(ngModel)]="openingWarehouseId" id="select-opening-warehouse">
                <option value="">Select Godown</option>
                <option *ngFor="let wh of warehouses()" [value]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
              </select>
            </div>

            <div class="form-group">
              <label>Product / Polymer *</label>
              <select class="form-control" [(ngModel)]="openingProductId" (change)="onOpeningProductSelect()" id="select-opening-product">
                <option value="">Select Polymer Item</option>
                <option *ngFor="let p of products()" [value]="p.id">{{ p.code }} - {{ p.name }} ({{ p.baseUnitCode }})</option>
              </select>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Primary Quantity *</label>
                <input type="number" class="form-control" [(ngModel)]="openingQuantity" placeholder="e.g. 5000" id="input-opening-qty" />
              </div>
              <div class="form-group col-6">
                <label>Primary Unit *</label>
                <input type="text" class="form-control" [(ngModel)]="openingUnitCode" placeholder="KG" id="input-opening-unit" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Secondary Bags Count (Optional)</label>
                <input type="number" class="form-control" [(ngModel)]="openingSecondaryQuantity" placeholder="e.g. 200" id="input-opening-sec-qty" />
              </div>
              <div class="form-group col-6">
                <label>Secondary Unit</label>
                <input type="text" class="form-control" [(ngModel)]="openingSecondaryUnitCode" placeholder="BAG" id="input-opening-sec-unit" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Unit Valuation Cost (₹)</label>
                <input type="number" class="form-control" [(ngModel)]="openingUnitCost" placeholder="e.g. 110.00" id="input-opening-cost" />
              </div>
              <div class="form-group col-6">
                <label>Batch / Lot # (Optional)</label>
                <input type="text" class="form-control" [(ngModel)]="openingBatchNumber" placeholder="LOT-2026-001" id="input-opening-batch" />
              </div>
            </div>

            <div class="form-group">
              <label>Notes / Justification</label>
              <textarea class="form-control" [(ngModel)]="openingNotes" rows="2" placeholder="Initial stock migration" id="input-opening-notes"></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="closeOpeningModal()">Cancel</button>
            <button class="btn btn-primary" (click)="saveOpeningBalance()" [disabled]="isSubmitting()" id="btn-save-opening-balance">
              {{ isSubmitting() ? 'Recording...' : 'Commit to Stock Ledger' }}
            </button>
          </div>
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
    .header-actions {
      display: flex;
      gap: 12px;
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
      backdrop-filter: blur(12px);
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
      font-size: 22px;
      font-weight: 700;
      color: #f1f5f9;
      font-family: 'JetBrains Mono', monospace;
    }
    .metric-value small {
      font-size: 13px;
      color: #94a3b8;
    }
    .metric-value.highlight {
      color: #38bdf8;
    }
    .filter-toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 16px;
      padding: 14px 20px;
      border-radius: 12px;
      margin-bottom: 20px;
      flex-wrap: wrap;
      background: rgba(30, 41, 59, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.08);
    }
    .search-box {
      position: relative;
      flex: 1;
      min-width: 260px;
    }
    .search-icon {
      position: absolute;
      left: 12px;
      top: 50%;
      transform: translateY(-50%);
      color: #94a3b8;
    }
    .search-box input {
      padding-left: 36px;
    }
    .filter-group {
      display: flex;
      gap: 12px;
      align-items: center;
      flex-wrap: wrap;
    }
    .form-control {
      background: rgba(15, 23, 42, 0.8);
      border: 1px solid rgba(255, 255, 255, 0.12);
      color: #f8fafc;
      border-radius: 8px;
      padding: 8px 14px;
      font-size: 14px;
      outline: none;
      transition: all 0.2s ease;
    }
    .form-control:focus {
      border-color: #38bdf8;
      box-shadow: 0 0 0 2px rgba(56, 189, 248, 0.2);
    }
    .form-row {
      display: flex;
      gap: 16px;
      margin-bottom: 14px;
    }
    .form-group {
      margin-bottom: 14px;
    }
    .form-group.col-6 {
      flex: 1;
      margin-bottom: 0;
    }
    .form-group label {
      display: block;
      font-size: 12px;
      font-weight: 600;
      color: #94a3b8;
      margin-bottom: 6px;
      text-transform: uppercase;
      letter-spacing: 0.5px;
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
    .btn-primary:hover {
      filter: brightness(1.1);
      transform: translateY(-1px);
    }
    .btn-secondary {
      background: rgba(56, 189, 248, 0.15);
      color: #38bdf8;
      border: 1px solid rgba(56, 189, 248, 0.3);
    }
    .btn-secondary:hover {
      background: rgba(56, 189, 248, 0.25);
    }
    .btn-outline {
      background: transparent;
      color: #cbd5e1;
      border: 1px solid rgba(255, 255, 255, 0.15);
    }
    .btn-outline:hover {
      background: rgba(255, 255, 255, 0.05);
      color: #fff;
    }
    .btn-sm {
      padding: 4px 10px;
      font-size: 12px;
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
    .badge-warehouse {
      background: rgba(99, 102, 241, 0.15);
      color: #818cf8;
      border: 1px solid rgba(99, 102, 241, 0.3);
    }
    .badge-category {
      background: rgba(14, 165, 233, 0.15);
      color: #38bdf8;
    }
    .badge-bags {
      background: rgba(234, 179, 8, 0.15);
      color: #facc15;
      border: 1px solid rgba(234, 179, 8, 0.3);
      font-family: 'JetBrains Mono', monospace;
    }
    .qty-pill {
      font-family: 'JetBrains Mono', monospace;
      font-weight: 700;
      font-size: 14px;
    }
    .qty-positive {
      color: #4ade80;
    }
    .qty-zero {
      color: #94a3b8;
    }
    .qty-negative {
      color: #f87171;
    }
    .font-mono {
      font-family: 'JetBrains Mono', monospace;
    }
    .font-bold {
      font-weight: 600;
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
    .text-success {
      color: #34d399;
    }
    .text-sm {
      font-size: 11px;
    }
    .block {
      display: block;
    }
    .empty-state {
      text-align: center;
      padding: 48px 16px;
      color: #94a3b8;
    }
    .empty-icon {
      font-size: 40px;
      display: block;
      margin-bottom: 12px;
    }
    .loading-state {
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
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.8);
      backdrop-filter: blur(8px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 16px;
    }
    .modal-card {
      width: 100%;
      background: #1e293b;
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 16px;
      box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
      overflow: hidden;
    }
    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 24px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.08);
    }
    .modal-header h3 {
      margin: 0;
      font-size: 18px;
      color: #f8fafc;
    }
    .btn-close {
      background: none;
      border: none;
      color: #94a3b8;
      font-size: 18px;
      cursor: pointer;
    }
    .modal-body {
      padding: 20px 24px;
    }
    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      padding: 16px 24px;
      border-top: 1px solid rgba(255, 255, 255, 0.08);
      background: rgba(15, 23, 42, 0.4);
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
    .alert-success {
      background: rgba(34, 197, 94, 0.15);
      color: #86efac;
      border: 1px solid rgba(34, 197, 94, 0.3);
    }
  `]
})
export class StockCatalogComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly stockItems = signal<ProductStockSummary[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly products = signal<Product[]>([]);

  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly showOpeningModal = signal(false);

  searchQuery = '';
  selectedWarehouseId: string | null = null;
  selectedCategoryId: string | null = null;

  // Opening balance fields
  openingWarehouseId = '';
  openingProductId = '';
  openingQuantity = 0;
  openingUnitCode = 'KG';
  openingSecondaryQuantity: number | null = null;
  openingSecondaryUnitCode = 'BAG';
  openingUnitCost = 0;
  openingBatchNumber = '';
  openingNotes = '';

  readonly totalSkus = computed(() => {
    const uniqueIds = new Set(this.stockItems().map(x => x.productId));
    return uniqueIds.size;
  });

  readonly totalWeight = computed(() => {
    return this.stockItems().reduce((acc, curr) => acc + (curr.quantity || 0), 0);
  });

  readonly totalBags = computed(() => {
    return this.stockItems().reduce((acc, curr) => acc + (curr.secondaryQuantity || 0), 0);
  });

  readonly totalValuation = computed(() => {
    return this.stockItems().reduce((acc, curr) => acc + (curr.totalValuation || 0), 0);
  });

  ngOnInit(): void {
    this.loadLookups();
    this.loadStock();
  }

  canAdjust(): boolean {
    return this.authService.hasPermission('STOCK_ADJUST');
  }

  loadLookups(): void {
    this.masterDataService.getWarehouses(undefined, true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.warehouses.set(res.data);
        }
      }
    });

    this.masterDataService.getCategories().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.categories.set(res.data);
        }
      }
    });

    this.masterDataService.getProducts(undefined, undefined, undefined, true, 1, 100).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.products.set(res.data);
        }
      }
    });
  }

  loadStock(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getStockSummary(
      this.selectedWarehouseId || undefined,
      this.selectedCategoryId || undefined,
      this.searchQuery.trim() || undefined
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.stockItems.set(res.data);
        } else {
          this.stockItems.set([]);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to load stock ledger summaries.');
      }
    });
  }

  onSearchChange(): void {
    this.loadStock();
  }

  viewLedger(warehouseId: string, productId: string): void {
    this.router.navigate(['/inventory/ledger'], {
      queryParams: { warehouseId, productId }
    });
  }

  goToTransfers(): void {
    this.router.navigate(['/inventory/transfers']);
  }

  openOpeningBalanceModal(): void {
    this.openingWarehouseId = this.warehouses()[0]?.id || '';
    this.openingProductId = this.products()[0]?.id || '';
    this.onOpeningProductSelect();
    this.openingQuantity = 0;
    this.openingSecondaryQuantity = null;
    this.openingBatchNumber = '';
    this.openingNotes = 'Opening stock balance migration';
    this.showOpeningModal.set(true);
  }

  closeOpeningModal(): void {
    this.showOpeningModal.set(false);
  }

  onOpeningProductSelect(): void {
    const prod = this.products().find(p => p.id === this.openingProductId);
    if (prod) {
      this.openingUnitCode = prod.baseUnitCode || 'KG';
      this.openingUnitCost = prod.purchasePrice || 0;
    }
  }

  saveOpeningBalance(): void {
    if (!this.openingWarehouseId || !this.openingProductId || this.openingQuantity <= 0) {
      this.errorMessage.set('Warehouse, Product, and positive Quantity are required.');
      return;
    }

    const request: RecordOpeningBalanceRequest = {
      warehouseId: this.openingWarehouseId,
      productId: this.openingProductId,
      quantity: this.openingQuantity,
      unitCode: this.openingUnitCode,
      secondaryQuantity: this.openingSecondaryQuantity || undefined,
      secondaryUnitCode: this.openingSecondaryQuantity ? this.openingSecondaryUnitCode : undefined,
      unitCost: this.openingUnitCost || 0,
      batchNumber: this.openingBatchNumber.trim() || undefined,
      notes: this.openingNotes.trim() || undefined
    };

    this.isSubmitting.set(true);
    this.inventoryService.recordOpeningBalance(request).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.successMessage.set('Opening stock movement successfully recorded in ledger.');
          this.closeOpeningModal();
          this.loadStock();
          setTimeout(() => this.successMessage.set(''), 4000);
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to record opening balance.');
      }
    });
  }
}
