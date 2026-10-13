import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InventoryService } from '../../core/services/inventory.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import {
  StockAdjustment,
  CreateStockAdjustmentRequest,
  AdjustmentReason
} from '../../core/models/inventory.models';
import { Warehouse, Product } from '../../core/models/master-data.models';

interface AdjustmentLineForm {
  productId: string;
  quantityChange: number;
  unitCode: string;
  secondaryQuantityChange: number | null;
  secondaryUnitCode: string;
  batchNumber: string;
  unitCost: number;
  lineNotes: string;
}

@Component({
  selector: 'app-stock-adjustments',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Stock Adjustments & Write-Offs</h1>
          <p class="page-subtitle">Mandatory reason-tracked balance adjustments for physical audits, damages, and shrinkage</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canAdjust()" class="btn btn-primary" (click)="openCreateModal()" id="btn-create-adjustment">
            <span>+ New Stock Adjustment</span>
          </button>
        </div>
      </div>

      <!-- Filters & Search Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="filterWarehouseId" (change)="loadAdjustments()" id="select-filter-adj-warehouse">
            <option [ngValue]="null">All Warehouses / Godowns</option>
            <option *ngFor="let wh of warehouses()" [ngValue]="wh.id">{{ wh.name }}</option>
          </select>

          <button class="btn btn-outline" (click)="loadAdjustments()" id="btn-refresh-adjustments">
            🔄 Refresh
          </button>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
      </div>
      <div *ngIf="successMessage()" class="alert alert-success" style="margin-bottom: 20px;">
        {{ successMessage() }}
      </div>

      <!-- Adjustments List Table -->
      <div class="glass-panel table-wrapper">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading adjustment records...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table" id="table-adjustments">
          <thead>
            <tr>
              <th>Adjustment #</th>
              <th>Date</th>
              <th>Godown / Warehouse</th>
              <th>Mandatory Reason</th>
              <th>Items Adjusted</th>
              <th>Status</th>
              <th>Created By</th>
              <th style="text-align: center;">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let adj of adjustments()" [id]="'adj-row-' + adj.id">
              <td class="font-mono text-accent font-bold">{{ adj.adjustmentNumber }}</td>
              <td class="font-mono text-muted">{{ adj.adjustmentDate | date:'yyyy-MM-dd' }}</td>
              <td>
                <span class="badge badge-warehouse">{{ adj.warehouseName }}</span>
              </td>
              <td>
                <span class="badge badge-reason">{{ adj.reasonName }}</span>
                <span *ngIf="adj.reasonDetails" class="text-muted text-xs block">{{ adj.reasonDetails }}</span>
              </td>
              <td>
                <div *ngFor="let item of adj.items" class="adjustment-item-summary">
                  <span class="font-bold text-light">{{ item.productName || item.productCode }}</span>:
                  <span class="font-mono" [class.text-success]="item.quantityChange > 0" [class.text-danger]="item.quantityChange < 0">
                    {{ item.quantityChange > 0 ? '+' : '' }}{{ item.quantityChange | number:'1.2-2' }} {{ item.unitCode }}
                  </span>
                  <span *ngIf="item.secondaryQuantityChange" class="badge badge-bags text-xs">
                    ({{ item.secondaryQuantityChange > 0 ? '+' : '' }}{{ item.secondaryQuantityChange | number:'1.0-0' }} {{ item.secondaryUnitCode || 'BAG' }})
                  </span>
                </div>
              </td>
              <td>
                <span class="badge badge-completed">{{ adj.statusName }}</span>
              </td>
              <td>
                <span class="text-light text-sm">{{ adj.createdBy }}</span>
                <span class="text-muted text-xs block">{{ adj.createdAt | date:'short' }}</span>
              </td>
              <td style="text-align: center;">
                <button class="btn btn-sm btn-outline" (click)="viewDetails(adj)" [id]="'btn-view-details-' + adj.id">
                  View Details
                </button>
              </td>
            </tr>
            <tr *ngIf="adjustments().length === 0">
              <td colspan="8" class="empty-state">
                <span class="empty-icon">⚖️</span>
                <p>No stock adjustments recorded yet.</p>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- New Adjustment Modal -->
      <div *ngIf="showCreateModal()" class="modal-backdrop">
        <div class="modal-card glass-panel" style="max-width: 850px;">
          <div class="modal-header">
            <h3>Record Stock Adjustment / Physical Audit</h3>
            <button class="btn-close" (click)="closeCreateModal()">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-row">
              <div class="form-group col-6">
                <label>Warehouse / Godown *</label>
                <select class="form-control" [(ngModel)]="warehouseId" id="select-adj-warehouse">
                  <option value="">Select Godown</option>
                  <option *ngFor="let wh of warehouses()" [value]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
                </select>
              </div>
              <div class="form-group col-6">
                <label>Adjustment Date *</label>
                <input type="date" class="form-control" [(ngModel)]="adjustmentDate" id="input-adj-date" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Mandatory Audit Reason *</label>
                <select class="form-control" [(ngModel)]="selectedReason" id="select-adj-reason">
                  <option [ngValue]="AdjustmentReason.PhysicalCountDiscrepancy">Physical Count Discrepancy</option>
                  <option [ngValue]="AdjustmentReason.Damage">Damage / Spillage</option>
                  <option [ngValue]="AdjustmentReason.Shrinkage">Shrinkage / Evaporation</option>
                  <option [ngValue]="AdjustmentReason.QualityDegradation">Quality Degradation / Rejection</option>
                  <option [ngValue]="AdjustmentReason.FoundStock">Found Stock / Surplus</option>
                  <option [ngValue]="AdjustmentReason.Expired">Expired / Obsolete</option>
                  <option [ngValue]="AdjustmentReason.Other">Other Justified Reason</option>
                </select>
              </div>
              <div class="form-group col-6">
                <label>Reason Details / Audit Ref *</label>
                <input type="text" class="form-control" [(ngModel)]="reasonDetails" placeholder="e.g. Audit Cycle Q3 physical verification" id="input-adj-reason-details" />
              </div>
            </div>

            <div class="form-group">
              <label>General Notes</label>
              <input type="text" class="form-control" [(ngModel)]="notes" placeholder="Approved by Warehouse Manager" id="input-adj-notes" />
            </div>

            <div class="section-divider">
              <h4>Adjustment Items (Delta +/-)</h4>
              <button class="btn btn-sm btn-secondary" (click)="addLineItem()" id="btn-add-adj-line">+ Add Item</button>
            </div>

            <div class="line-items-container">
              <div *ngFor="let line of lineItems; let i = index" class="line-item-row" [id]="'adj-line-item-' + i">
                <div class="line-col flex-2">
                  <label class="text-xs">Product *</label>
                  <select class="form-control" [(ngModel)]="line.productId" (change)="onProductSelect(line)" [id]="'select-adj-product-' + i">
                    <option value="">Select Polymer Item</option>
                    <option *ngFor="let p of products()" [value]="p.id">{{ p.code }} - {{ p.name }}</option>
                  </select>
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Delta Qty (+/-) *</label>
                  <input type="number" class="form-control" [(ngModel)]="line.quantityChange" placeholder="Qty change" [id]="'input-adj-qty-' + i" />
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Delta Bags</label>
                  <input type="number" class="form-control" [(ngModel)]="line.secondaryQuantityChange" placeholder="Bags" [id]="'input-adj-bags-' + i" />
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Unit Cost (₹)</label>
                  <input type="number" class="form-control" [(ngModel)]="line.unitCost" placeholder="Cost" [id]="'input-adj-cost-' + i" />
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Batch / Lot</label>
                  <input type="text" class="form-control" [(ngModel)]="line.batchNumber" placeholder="Lot #" [id]="'input-adj-lot-' + i" />
                </div>
                <div class="line-col col-remove">
                  <button *ngIf="lineItems.length > 1" class="btn btn-sm btn-remove" (click)="removeLineItem(i)">✕</button>
                </div>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="closeCreateModal()">Cancel</button>
            <button class="btn btn-primary" (click)="submitAdjustment()" [disabled]="isSubmitting()" id="btn-submit-adjustment">
              {{ isSubmitting() ? 'Recording...' : 'Commit Adjustment' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedAdjustment()" class="modal-backdrop">
        <div class="modal-card glass-panel" style="max-width: 600px;">
          <div class="modal-header">
            <h3>Adjustment Details: {{ selectedAdjustment()?.adjustmentNumber }}</h3>
            <button class="btn-close" (click)="selectedAdjustment.set(null)">✕</button>
          </div>
          <div class="modal-body">
            <div class="detail-grid">
              <div>
                <span class="text-muted text-xs">Godown / Warehouse</span>
                <p class="font-bold text-light">{{ selectedAdjustment()?.warehouseName }}</p>
              </div>
              <div>
                <span class="text-muted text-xs">Date</span>
                <p class="font-mono">{{ selectedAdjustment()?.adjustmentDate | date:'yyyy-MM-dd' }}</p>
              </div>
              <div>
                <span class="text-muted text-xs">Reason</span>
                <p><span class="badge badge-reason">{{ selectedAdjustment()?.reasonName }}</span></p>
              </div>
              <div>
                <span class="text-muted text-xs">Status</span>
                <p><span class="badge badge-completed">{{ selectedAdjustment()?.statusName }}</span></p>
              </div>
            </div>

            <div *ngIf="selectedAdjustment()?.reasonDetails" style="margin-bottom: 12px;">
              <span class="text-muted text-xs">Reason Details</span>
              <p class="text-light">{{ selectedAdjustment()?.reasonDetails }}</p>
            </div>

            <h4 style="margin: 16px 0 8px 0; font-size: 14px;">Adjusted Items</h4>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th style="text-align: right;">Delta Qty</th>
                  <th style="text-align: right;">Delta Bags</th>
                  <th style="text-align: right;">Cost</th>
                  <th>Batch</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedAdjustment()?.items">
                  <td>{{ item.productName || item.productCode }}</td>
                  <td style="text-align: right;" class="font-mono font-bold" [class.text-success]="item.quantityChange > 0" [class.text-danger]="item.quantityChange < 0">
                    {{ item.quantityChange > 0 ? '+' : '' }}{{ item.quantityChange | number:'1.2-2' }} {{ item.unitCode }}
                  </td>
                  <td style="text-align: right;" class="font-mono">{{ item.secondaryQuantityChange || '—' }}</td>
                  <td style="text-align: right;" class="font-mono text-muted">₹{{ item.unitCost | number:'1.2-2' }}</td>
                  <td class="font-mono text-muted">{{ item.batchNumber || '—' }}</td>
                </tr>
              </tbody>
            </table>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="selectedAdjustment.set(null)">Close</button>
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
    .filter-toolbar {
      padding: 14px 20px;
      border-radius: 12px;
      margin-bottom: 20px;
      background: rgba(30, 41, 59, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.08);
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
    }
    .section-divider {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin: 20px 0 12px 0;
      padding-bottom: 8px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.08);
    }
    .section-divider h4 {
      margin: 0;
      font-size: 14px;
      color: #f8fafc;
    }
    .line-items-container {
      display: flex;
      flex-direction: column;
      gap: 10px;
      margin-bottom: 16px;
      max-height: 250px;
      overflow-y: auto;
    }
    .line-item-row {
      display: flex;
      gap: 10px;
      align-items: flex-end;
      background: rgba(15, 23, 42, 0.5);
      padding: 10px;
      border-radius: 8px;
    }
    .line-col {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .line-col.flex-2 { flex: 2; }
    .line-col.flex-1 { flex: 1; }
    .line-col.col-remove { width: 32px; justify-content: flex-end; }
    .btn-remove {
      background: rgba(239, 68, 68, 0.2);
      color: #f87171;
      border: 1px solid rgba(239, 68, 68, 0.3);
      border-radius: 6px;
      padding: 6px 10px;
    }
    .detail-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 16px;
      margin-bottom: 16px;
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
    .badge-reason {
      background: rgba(168, 85, 247, 0.15);
      color: #c084fc;
      border: 1px solid rgba(168, 85, 247, 0.3);
    }
    .badge-completed {
      background: rgba(34, 197, 94, 0.15);
      color: #4ade80;
      border: 1px solid rgba(34, 197, 94, 0.3);
    }
    .badge-bags {
      background: rgba(234, 179, 8, 0.15);
      color: #facc15;
    }
    .adjustment-item-summary {
      margin-bottom: 4px;
    }
    .font-mono { font-family: 'JetBrains Mono', monospace; }
    .font-bold { font-weight: 600; }
    .text-light { color: #f8fafc; }
    .text-muted { color: #64748b; }
    .text-accent { color: #38bdf8; }
    .text-success { color: #34d399; }
    .text-danger { color: #f87171; }
    .text-sm { font-size: 12px; }
    .text-xs { font-size: 11px; }
    .block { display: block; }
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
    .btn-secondary {
      background: rgba(56, 189, 248, 0.15);
      color: #38bdf8;
      border: 1px solid rgba(56, 189, 248, 0.3);
    }
    .btn-outline {
      background: transparent;
      color: #cbd5e1;
      border: 1px solid rgba(255, 255, 255, 0.15);
    }
    .btn-sm {
      padding: 4px 10px;
      font-size: 12px;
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
    .modal-header h3 { margin: 0; font-size: 18px; color: #f8fafc; }
    .btn-close {
      background: none;
      border: none;
      color: #94a3b8;
      font-size: 18px;
      cursor: pointer;
    }
    .modal-body { padding: 20px 24px; }
    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      padding: 16px 24px;
      border-top: 1px solid rgba(255, 255, 255, 0.08);
      background: rgba(15, 23, 42, 0.4);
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
    .alert-success {
      background: rgba(34, 197, 94, 0.15);
      color: #86efac;
      border: 1px solid rgba(34, 197, 94, 0.3);
    }
  `]
})
export class StockAdjustmentsComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly AdjustmentReason = AdjustmentReason;

  readonly adjustments = signal<StockAdjustment[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly products = signal<Product[]>([]);

  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly showCreateModal = signal(false);
  readonly selectedAdjustment = signal<StockAdjustment | null>(null);

  filterWarehouseId: string | null = null;

  // New adjustment form
  warehouseId = '';
  adjustmentDate = new Date().toISOString().substring(0, 10);
  selectedReason = AdjustmentReason.PhysicalCountDiscrepancy;
  reasonDetails = '';
  notes = '';
  lineItems: AdjustmentLineForm[] = [];

  ngOnInit(): void {
    this.loadLookups();
    this.loadAdjustments();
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

    this.masterDataService.getProducts(undefined, undefined, undefined, true, 1, 100).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.products.set(res.data);
        }
      }
    });
  }

  loadAdjustments(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getAdjustments(
      this.filterWarehouseId || undefined,
      1,
      50
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.adjustments.set(res.data.items || []);
        } else {
          this.adjustments.set([]);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to load stock adjustment records.');
      }
    });
  }

  openCreateModal(): void {
    this.warehouseId = this.warehouses()[0]?.id || '';
    this.adjustmentDate = new Date().toISOString().substring(0, 10);
    this.selectedReason = AdjustmentReason.PhysicalCountDiscrepancy;
    this.reasonDetails = 'Physical audit count variance';
    this.notes = '';
    this.lineItems = [
      {
        productId: this.products()[0]?.id || '',
        quantityChange: -10,
        unitCode: this.products()[0]?.baseUnitCode || 'KG',
        secondaryQuantityChange: null,
        secondaryUnitCode: 'BAG',
        unitCost: this.products()[0]?.purchasePrice || 0,
        batchNumber: '',
        lineNotes: ''
      }
    ];
    this.showCreateModal.set(true);
  }

  closeCreateModal(): void {
    this.showCreateModal.set(false);
  }

  addLineItem(): void {
    const prod = this.products()[0];
    this.lineItems.push({
      productId: prod?.id || '',
      quantityChange: 0,
      unitCode: prod?.baseUnitCode || 'KG',
      secondaryQuantityChange: null,
      secondaryUnitCode: 'BAG',
      unitCost: prod?.purchasePrice || 0,
      batchNumber: '',
      lineNotes: ''
    });
  }

  removeLineItem(index: number): void {
    this.lineItems.splice(index, 1);
  }

  onProductSelect(line: AdjustmentLineForm): void {
    const prod = this.products().find(p => p.id === line.productId);
    if (prod) {
      line.unitCode = prod.baseUnitCode || 'KG';
      line.unitCost = prod.purchasePrice || 0;
    }
  }

  submitAdjustment(): void {
    if (!this.warehouseId) {
      this.errorMessage.set('Warehouse is required.');
      return;
    }

    if (!this.reasonDetails.trim()) {
      this.errorMessage.set('Mandatory audit reason details are required.');
      return;
    }

    if (this.lineItems.length === 0 || this.lineItems.some(l => !l.productId || l.quantityChange === 0)) {
      this.errorMessage.set('All items must have a valid product and non-zero quantity change.');
      return;
    }

    const request: CreateStockAdjustmentRequest = {
      warehouseId: this.warehouseId,
      adjustmentDate: this.adjustmentDate,
      reason: this.selectedReason,
      reasonDetails: this.reasonDetails.trim(),
      notes: this.notes.trim() || undefined,
      items: this.lineItems.map(l => ({
        productId: l.productId,
        quantityChange: l.quantityChange,
        unitCode: l.unitCode,
        secondaryQuantityChange: l.secondaryQuantityChange || undefined,
        secondaryUnitCode: l.secondaryQuantityChange ? l.secondaryUnitCode : undefined,
        batchNumber: l.batchNumber.trim() || undefined,
        unitCost: l.unitCost || 0,
        lineNotes: l.lineNotes.trim() || undefined
      }))
    };

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    this.inventoryService.createAdjustment(request).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.successMessage.set(`Adjustment ${res.data.adjustmentNumber} recorded successfully.`);
          this.closeCreateModal();
          this.loadAdjustments();
          setTimeout(() => this.successMessage.set(''), 4000);
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to record adjustment. Insufficient stock may be blocking negative change.');
      }
    });
  }

  viewDetails(adj: StockAdjustment): void {
    this.selectedAdjustment.set(adj);
  }
}
