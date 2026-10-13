import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InventoryService } from '../../core/services/inventory.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import {
  WarehouseTransfer,
  CreateWarehouseTransferRequest,
  CreateWarehouseTransferItemRequest
} from '../../core/models/inventory.models';
import { Warehouse, Product } from '../../core/models/master-data.models';

interface TransferLineForm {
  productId: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity: number | null;
  secondaryUnitCode: string;
  batchNumber: string;
}

@Component({
  selector: 'app-warehouse-transfers',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Inter-Warehouse Transfers</h1>
          <p class="page-subtitle">Atomic godown-to-godown stock movements with simultaneous source deduction and destination credit</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canTransfer()" class="btn btn-primary" (click)="openCreateModal()" id="btn-create-transfer">
            <span>+ New Warehouse Transfer</span>
          </button>
        </div>
      </div>

      <!-- Filters & Search Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="filterSourceWarehouseId" (change)="loadTransfers()" id="select-filter-source">
            <option [ngValue]="null">All Source Warehouses</option>
            <option *ngFor="let wh of warehouses()" [ngValue]="wh.id">{{ wh.name }}</option>
          </select>

          <select class="form-control" [(ngModel)]="filterDestWarehouseId" (change)="loadTransfers()" id="select-filter-dest">
            <option [ngValue]="null">All Destination Warehouses</option>
            <option *ngFor="let wh of warehouses()" [ngValue]="wh.id">{{ wh.name }}</option>
          </select>

          <button class="btn btn-outline" (click)="loadTransfers()" id="btn-refresh-transfers">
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

      <!-- Transfers List Table -->
      <div class="glass-panel table-wrapper">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading transfer orders...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table" id="table-transfers">
          <thead>
            <tr>
              <th>Transfer #</th>
              <th>Date</th>
              <th>Source Godown</th>
              <th>Destination Godown</th>
              <th>Items Transferred</th>
              <th>Status</th>
              <th>Created By</th>
              <th style="text-align: center;">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let t of transfers()" [id]="'transfer-row-' + t.id">
              <td class="font-mono text-accent font-bold">{{ t.transferNumber }}</td>
              <td class="font-mono text-muted">{{ t.transferDate | date:'yyyy-MM-dd' }}</td>
              <td>
                <span class="badge badge-source">{{ t.sourceWarehouseName }}</span>
              </td>
              <td>
                <span class="badge badge-dest">{{ t.destinationWarehouseName }}</span>
              </td>
              <td>
                <div *ngFor="let item of t.items" class="transfer-item-summary">
                  <span class="font-bold text-light">{{ item.productName || item.productCode }}</span>:
                  <span class="font-mono text-success">{{ item.quantity | number:'1.2-2' }} {{ item.unitCode }}</span>
                  <span *ngIf="item.secondaryQuantity" class="badge badge-bags text-xs">
                    ({{ item.secondaryQuantity | number:'1.0-0' }} {{ item.secondaryUnitCode || 'BAG' }})
                  </span>
                </div>
              </td>
              <td>
                <span class="badge badge-completed">{{ t.statusName }}</span>
              </td>
              <td>
                <span class="text-light text-sm">{{ t.createdBy }}</span>
                <span class="text-muted text-xs block">{{ t.createdAt | date:'short' }}</span>
              </td>
              <td style="text-align: center;">
                <button class="btn btn-sm btn-outline" (click)="viewDetails(t)" [id]="'btn-view-details-' + t.id">
                  View Details
                </button>
              </td>
            </tr>
            <tr *ngIf="transfers().length === 0">
              <td colspan="8" class="empty-state">
                <span class="empty-icon">⇄</span>
                <p>No warehouse transfers recorded yet.</p>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- New Transfer Modal -->
      <div *ngIf="showCreateModal()" class="modal-backdrop">
        <div class="modal-card glass-panel" style="max-width: 800px;">
          <div class="modal-header">
            <h3>Record Inter-Warehouse Transfer</h3>
            <button class="btn-close" (click)="closeCreateModal()">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-row">
              <div class="form-group col-6">
                <label>Source Warehouse (Origin) *</label>
                <select class="form-control" [(ngModel)]="sourceWarehouseId" id="select-source-warehouse">
                  <option value="">Select Origin Godown</option>
                  <option *ngFor="let wh of warehouses()" [value]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
                </select>
              </div>
              <div class="form-group col-6">
                <label>Destination Warehouse (Target) *</label>
                <select class="form-control" [(ngModel)]="destWarehouseId" id="select-dest-warehouse">
                  <option value="">Select Destination Godown</option>
                  <option *ngFor="let wh of warehouses()" [value]="wh.id">{{ wh.name }} ({{ wh.code }})</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Transfer Date *</label>
                <input type="date" class="form-control" [(ngModel)]="transferDate" id="input-transfer-date" />
              </div>
              <div class="form-group col-6">
                <label>Notes / Vehicle / Dispatch #</label>
                <input type="text" class="form-control" [(ngModel)]="notes" placeholder="e.g. MH-04-AB-1234 dispatch" id="input-transfer-notes" />
              </div>
            </div>

            <div class="section-divider">
              <h4>Transfer Line Items</h4>
              <button class="btn btn-sm btn-secondary" (click)="addLineItem()" id="btn-add-transfer-line">+ Add Line</button>
            </div>

            <div class="line-items-container">
              <div *ngFor="let line of lineItems; let i = index" class="line-item-row" [id]="'line-item-' + i">
                <div class="line-col flex-2">
                  <label class="text-xs">Product *</label>
                  <select class="form-control" [(ngModel)]="line.productId" (change)="onProductSelect(line)" [id]="'select-product-' + i">
                    <option value="">Select Polymer Item</option>
                    <option *ngFor="let p of products()" [value]="p.id">{{ p.code }} - {{ p.name }}</option>
                  </select>
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Quantity ({{ line.unitCode }}) *</label>
                  <input type="number" class="form-control" [(ngModel)]="line.quantity" placeholder="Qty" [id]="'input-qty-' + i" />
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Bags (Optional)</label>
                  <input type="number" class="form-control" [(ngModel)]="line.secondaryQuantity" placeholder="Bags" [id]="'input-bags-' + i" />
                </div>
                <div class="line-col flex-1">
                  <label class="text-xs">Batch / Lot</label>
                  <input type="text" class="form-control" [(ngModel)]="line.batchNumber" placeholder="Lot #" [id]="'input-lot-' + i" />
                </div>
                <div class="line-col col-remove">
                  <button *ngIf="lineItems.length > 1" class="btn btn-sm btn-remove" (click)="removeLineItem(i)">✕</button>
                </div>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="closeCreateModal()">Cancel</button>
            <button class="btn btn-primary" (click)="submitTransfer()" [disabled]="isSubmitting()" id="btn-submit-transfer">
              {{ isSubmitting() ? 'Executing Transfer...' : 'Execute Atomic Transfer' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedTransfer()" class="modal-backdrop">
        <div class="modal-card glass-panel" style="max-width: 600px;">
          <div class="modal-header">
            <h3>Transfer Details: {{ selectedTransfer()?.transferNumber }}</h3>
            <button class="btn-close" (click)="selectedTransfer.set(null)">✕</button>
          </div>
          <div class="modal-body">
            <div class="detail-grid">
              <div>
                <span class="text-muted text-xs">Origin</span>
                <p class="font-bold text-light">{{ selectedTransfer()?.sourceWarehouseName }}</p>
              </div>
              <div>
                <span class="text-muted text-xs">Destination</span>
                <p class="font-bold text-light">{{ selectedTransfer()?.destinationWarehouseName }}</p>
              </div>
              <div>
                <span class="text-muted text-xs">Transfer Date</span>
                <p class="font-mono">{{ selectedTransfer()?.transferDate | date:'yyyy-MM-dd' }}</p>
              </div>
              <div>
                <span class="text-muted text-xs">Status</span>
                <p><span class="badge badge-completed">{{ selectedTransfer()?.statusName }}</span></p>
              </div>
            </div>

            <div *ngIf="selectedTransfer()?.notes" style="margin-bottom: 16px;">
              <span class="text-muted text-xs">Notes</span>
              <p class="text-light">{{ selectedTransfer()?.notes }}</p>
            </div>

            <h4 style="margin: 16px 0 8px 0; font-size: 14px;">Items List</h4>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th style="text-align: right;">Quantity</th>
                  <th style="text-align: right;">Bags</th>
                  <th>Batch</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedTransfer()?.items">
                  <td>{{ item.productName || item.productCode }}</td>
                  <td style="text-align: right;" class="font-mono font-bold text-success">{{ item.quantity | number:'1.2-2' }} {{ item.unitCode }}</td>
                  <td style="text-align: right;" class="font-mono">{{ item.secondaryQuantity || '—' }}</td>
                  <td class="font-mono text-muted">{{ item.batchNumber || '—' }}</td>
                </tr>
              </tbody>
            </table>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="selectedTransfer.set(null)">Close</button>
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
    .badge-source {
      background: rgba(249, 115, 22, 0.15);
      color: #fb923c;
      border: 1px solid rgba(249, 115, 22, 0.3);
    }
    .badge-dest {
      background: rgba(6, 182, 212, 0.15);
      color: #22d3ee;
      border: 1px solid rgba(6, 182, 212, 0.3);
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
    .transfer-item-summary {
      margin-bottom: 4px;
    }
    .font-mono { font-family: 'JetBrains Mono', monospace; }
    .font-bold { font-weight: 600; }
    .text-light { color: #f8fafc; }
    .text-muted { color: #64748b; }
    .text-accent { color: #38bdf8; }
    .text-success { color: #34d399; }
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
export class WarehouseTransfersComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly transfers = signal<WarehouseTransfer[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly products = signal<Product[]>([]);

  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly showCreateModal = signal(false);
  readonly selectedTransfer = signal<WarehouseTransfer | null>(null);

  filterSourceWarehouseId: string | null = null;
  filterDestWarehouseId: string | null = null;

  // New transfer form
  sourceWarehouseId = '';
  destWarehouseId = '';
  transferDate = new Date().toISOString().substring(0, 10);
  notes = '';
  lineItems: TransferLineForm[] = [];

  ngOnInit(): void {
    this.loadLookups();
    this.loadTransfers();
  }

  canTransfer(): boolean {
    return this.authService.hasPermission('STOCK_TRANSFER');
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

  loadTransfers(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getTransfers(
      this.filterSourceWarehouseId || undefined,
      this.filterDestWarehouseId || undefined,
      1,
      50
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.transfers.set(res.data.items || []);
        } else {
          this.transfers.set([]);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to load transfer history.');
      }
    });
  }

  openCreateModal(): void {
    this.sourceWarehouseId = this.warehouses()[0]?.id || '';
    this.destWarehouseId = this.warehouses()[1]?.id || '';
    this.transferDate = new Date().toISOString().substring(0, 10);
    this.notes = '';
    this.lineItems = [
      {
        productId: this.products()[0]?.id || '',
        quantity: 100,
        unitCode: this.products()[0]?.baseUnitCode || 'KG',
        secondaryQuantity: null,
        secondaryUnitCode: 'BAG',
        batchNumber: ''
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
      quantity: 100,
      unitCode: prod?.baseUnitCode || 'KG',
      secondaryQuantity: null,
      secondaryUnitCode: 'BAG',
      batchNumber: ''
    });
  }

  removeLineItem(index: number): void {
    this.lineItems.splice(index, 1);
  }

  onProductSelect(line: TransferLineForm): void {
    const prod = this.products().find(p => p.id === line.productId);
    if (prod) {
      line.unitCode = prod.baseUnitCode || 'KG';
    }
  }

  submitTransfer(): void {
    if (!this.sourceWarehouseId || !this.destWarehouseId) {
      this.errorMessage.set('Source and destination warehouses are required.');
      return;
    }

    if (this.sourceWarehouseId === this.destWarehouseId) {
      this.errorMessage.set('Source and destination warehouses cannot be the same.');
      return;
    }

    if (this.lineItems.length === 0 || this.lineItems.some(l => !l.productId || l.quantity <= 0)) {
      this.errorMessage.set('All line items must have a valid product and positive quantity.');
      return;
    }

    const request: CreateWarehouseTransferRequest = {
      sourceWarehouseId: this.sourceWarehouseId,
      destinationWarehouseId: this.destWarehouseId,
      transferDate: this.transferDate,
      notes: this.notes.trim() || undefined,
      items: this.lineItems.map(l => ({
        productId: l.productId,
        quantity: l.quantity,
        unitCode: l.unitCode,
        secondaryQuantity: l.secondaryQuantity || undefined,
        secondaryUnitCode: l.secondaryQuantity ? l.secondaryUnitCode : undefined,
        batchNumber: l.batchNumber.trim() || undefined
      }))
    };

    this.isSubmitting.set(true);
    this.errorMessage.set('');

    this.inventoryService.createTransfer(request).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.successMessage.set(`Transfer ${res.data.transferNumber} executed successfully.`);
          this.closeCreateModal();
          this.loadTransfers();
          setTimeout(() => this.successMessage.set(''), 4000);
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to execute transfer. Insufficient stock may be the cause.');
      }
    });
  }

  viewDetails(t: WarehouseTransfer): void {
    this.selectedTransfer.set(t);
  }
}
