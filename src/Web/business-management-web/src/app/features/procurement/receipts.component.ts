import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ProcurementService } from '../../core/services/procurement.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { GoodsReceipt, GoodsReceiptStatus, CreateGoodsReceiptRequest, CreateGoodsReceiptItemRequest, PurchaseOrder } from '../../core/models/procurement.models';
import { Party, Product, Branch, Warehouse } from '../../core/models/master-data.models';

interface ReceiptItemForm {
  productId: string;
  receivedQty: number; // KG
  unitCode: string;
  receivedBags?: number; // Dual unit bags
  batchNumber?: string;
  remarks?: string;
}

@Component({
  selector: 'app-goods-receipts',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Goods Receipt Notes (GRN)</h1>
          <p class="page-subtitle">Track physical incoming deliveries, dual-unit bags & weight verification, and commit to stock ledger</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canCreate()" class="btn btn-primary" (click)="openCreateModal()" id="btn-create-grn">
            <span>+ New Goods Receipt</span>
          </button>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadReceipts()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Inspected</option>
            <option [ngValue]="3">Posted (Stock Added)</option>
            <option [ngValue]="4">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="warehouseFilter" (change)="loadReceipts()" id="select-warehouse-filter">
            <option [ngValue]="null">All Warehouses</option>
            <option *ngFor="let w of warehouses()" [ngValue]="w.id">{{ w.name }}</option>
          </select>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
      </div>
      <div *ngIf="successMessage()" class="alert alert-success" style="margin-bottom: 20px;">
        {{ successMessage() }}
      </div>

      <!-- Table -->
      <div class="glass-panel table-card">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading goods receipt notes...</p>
        </div>

        <div *ngIf="!isLoading() && receipts().length === 0" class="empty-state">
          <div class="empty-icon">📥</div>
          <h3>No goods receipts found</h3>
          <p>Create a receipt note when a supplier delivers plastic granules or raw materials to a warehouse.</p>
        </div>

        <div *ngIf="!isLoading() && receipts().length > 0" class="table-responsive">
          <table class="data-table">
            <thead>
              <tr>
                <th>GRN Number</th>
                <th>Supplier</th>
                <th>Godown / Warehouse</th>
                <th>Receipt Date</th>
                <th>Challan / Vehicle</th>
                <th>Dual-Unit Quantity</th>
                <th>Status</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let grn of receipts()">
                <td>
                  <span class="mono-badge font-bold">{{ grn.grnNumber }}</span>
                  <div *ngIf="grn.purchaseOrderNumber" class="text-xs text-dim">PO: {{ grn.purchaseOrderNumber }}</div>
                </td>
                <td>
                  <div class="cell-main">{{ grn.supplierName }}</div>
                </td>
                <td>
                  <div class="cell-main">{{ grn.warehouseName }}</div>
                  <div class="text-xs text-dim">{{ grn.branchName }}</div>
                </td>
                <td>{{ grn.receivedDate | date:'mediumDate' }}</td>
                <td>
                  <div class="text-xs font-bold">{{ grn.challanNumber || 'No Challan' }}</div>
                  <div class="text-xs text-dim">{{ grn.vehicleNumber || 'No Vehicle' }}</div>
                </td>
                <td>
                  <div *ngFor="let item of grn.items">
                    <span class="font-bold">{{ item.receivedQty }} {{ item.unitCode }}</span>
                    <span *ngIf="item.receivedBags" class="tag-bag">({{ item.receivedBags }} Bags)</span>
                  </div>
                </td>
                <td>
                  <span class="status-badge" [ngClass]="getStatusClass(grn.status)">
                    {{ grn.statusName }}
                  </span>
                </td>
                <td class="text-right actions-cell">
                  <!-- Inspect Action -->
                  <button *ngIf="grn.status === 1 && canCreate()" class="btn-icon" (click)="openInspectModal(grn)" title="Perform QC Inspection">
                    🔍
                  </button>
                  <!-- Post to Inventory Action -->
                  <button *ngIf="(grn.status === 1 || grn.status === 2) && canPost()" class="btn-icon success" (click)="postReceipt(grn)" title="Post & Update Stock Ledger">
                    📦
                  </button>
                  <!-- View Details Action -->
                  <button class="btn-icon" (click)="selectedGrn = grn" title="View Details">
                    👁️
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Create GRN Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2>Record Goods Receipt Note (GRN)</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveReceipt()" class="modal-body">
            <div class="form-row">
              <div class="form-group col-6">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newReceipt.branchId" name="branchId" required (change)="onBranchChanged()">
                  <option value="" disabled>Select Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }} ({{ b.code }})</option>
                </select>
              </div>

              <div class="form-group col-6">
                <label>Warehouse / Godown *</label>
                <select class="form-control" [(ngModel)]="newReceipt.warehouseId" name="warehouseId" required>
                  <option value="" disabled>Select Warehouse</option>
                  <option *ngFor="let w of filteredWarehouses()" [value]="w.id">{{ w.name }} ({{ w.code }})</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Supplier *</label>
                <select class="form-control" [(ngModel)]="newReceipt.supplierId" name="supplierId" required>
                  <option value="" disabled>Select Supplier</option>
                  <option *ngFor="let s of suppliers()" [value]="s.id">{{ s.name }} ({{ s.code }})</option>
                </select>
              </div>

              <div class="form-group col-6">
                <label>Link Purchase Order (Optional)</label>
                <select class="form-control" [(ngModel)]="newReceipt.purchaseOrderId" name="purchaseOrderId">
                  <option [ngValue]="undefined">Direct Receipt (No PO)</option>
                  <option *ngFor="let po of openPurchaseOrders()" [value]="po.id">{{ po.orderNumber }} - ₹{{ po.totalAmount | number:'1.2-2' }}</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-4">
                <label>Receipt Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newReceipt.receivedDate" name="receivedDate" required />
              </div>
              <div class="form-group col-4">
                <label>Delivery Challan No.</label>
                <input type="text" class="form-control" [(ngModel)]="newReceipt.challanNumber" name="challanNumber" placeholder="e.g. DC-9981" />
              </div>
              <div class="form-group col-4">
                <label>Vehicle No.</label>
                <input type="text" class="form-control" [(ngModel)]="newReceipt.vehicleNumber" name="vehicleNumber" placeholder="e.g. MH-04-1234" />
              </div>
            </div>

            <!-- Items Section -->
            <div class="line-items-section">
              <div class="section-title-bar">
                <div>
                  <h3>Received Materials (Dual-Unit)</h3>
                  <p class="text-xs text-dim">Record both weight in KG and piece/bag count for plastic trading</p>
                </div>
                <button type="button" class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Material</button>
              </div>

              <table class="items-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 140px;">Received Qty (KG) *</th>
                    <th style="width: 130px;">Bags Count</th>
                    <th style="width: 140px;">Batch / Lot No.</th>
                    <th>Remarks</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of receiptItems; let i = index">
                    <td>
                      <select class="form-control form-control-sm" [(ngModel)]="item.productId" name="itemProduct_{{i}}" (change)="onProductSelected(item)" required>
                        <option value="" disabled>Select Polymer</option>
                        <option *ngFor="let p of products()" [value]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.receivedQty" name="itemQty_{{i}}" (input)="onWeightInput(item)" min="0.0001" step="any" placeholder="Weight" required />
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.receivedBags" name="itemBags_{{i}}" (input)="onBagsInput(item)" min="0" step="1" placeholder="Bags" />
                    </td>
                    <td>
                      <input type="text" class="form-control form-control-sm mono" [(ngModel)]="item.batchNumber" name="itemBatch_{{i}}" placeholder="Batch/Lot" />
                    </td>
                    <td>
                      <input type="text" class="form-control form-control-sm" [(ngModel)]="item.remarks" name="itemRemarks_{{i}}" placeholder="Seal/Quality note" />
                    </td>
                    <td>
                      <button type="button" class="btn-icon danger" (click)="removeLineItem(i)" *ngIf="receiptItems.length > 1">✕</button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="form-group" style="margin-top: 15px;">
              <label>Gate Inward Notes</label>
              <textarea class="form-control" [(ngModel)]="newReceipt.notes" name="notes" rows="2" placeholder="Unloading notes, driver info..."></textarea>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSaving || receiptItems.length === 0">
                <span *ngIf="isSaving">Saving...</span>
                <span *ngIf="!isSaving">Save Goods Receipt</span>
              </button>
            </div>
          </form>
        </div>
      </div>

      <!-- Inspect QC Modal -->
      <div *ngIf="inspectingGrn" class="modal-backdrop" (click)="inspectingGrn = null">
        <div class="modal-container glass-panel" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2>QC Quality Inspection — {{ inspectingGrn.grnNumber }}</h2>
            <button class="close-btn" (click)="inspectingGrn = null">✕</button>
          </div>

          <form (ngSubmit)="submitInspection()" class="modal-body">
            <div class="form-group">
              <label>Inspected By *</label>
              <input type="text" class="form-control" [(ngModel)]="inspectorName" name="inspectorName" required placeholder="Inspector name or ID" />
            </div>

            <div class="form-group">
              <label>QC Notes / Test Report</label>
              <textarea class="form-control" [(ngModel)]="inspectionNotes" name="inspectionNotes" rows="3" placeholder="Tested Melt Flow Index (MFI), density, moisture..."></textarea>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="inspectingGrn = null">Cancel</button>
              <button type="submit" class="btn btn-primary">Mark Inspected</button>
            </div>
          </form>
        </div>
      </div>

      <!-- View GRN Modal -->
      <div *ngIf="selectedGrn" class="modal-backdrop" (click)="selectedGrn = null">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <div>
              <h2>GRN {{ selectedGrn.grnNumber }}</h2>
              <span class="status-badge" [ngClass]="getStatusClass(selectedGrn.status)">{{ selectedGrn.statusName }}</span>
            </div>
            <button class="close-btn" (click)="selectedGrn = null">✕</button>
          </div>

          <div class="modal-body">
            <div class="info-grid">
              <div><span class="info-label">Supplier:</span> {{ selectedGrn.supplierName }}</div>
              <div><span class="info-label">Warehouse:</span> {{ selectedGrn.warehouseName }}</div>
              <div><span class="info-label">Receipt Date:</span> {{ selectedGrn.receivedDate | date:'mediumDate' }}</div>
              <div><span class="info-label">Challan:</span> {{ selectedGrn.challanNumber || 'N/A' }}</div>
              <div><span class="info-label">Vehicle:</span> {{ selectedGrn.vehicleNumber || 'N/A' }}</div>
              <div><span class="info-label">PO Ref:</span> {{ selectedGrn.purchaseOrderNumber || 'Direct' }}</div>
              <div><span class="info-label">Inspected By:</span> {{ selectedGrn.inspectedBy || 'Pending' }}</div>
              <div><span class="info-label">Posted By:</span> {{ selectedGrn.postedBy || 'Not Posted' }}</div>
            </div>

            <h3 style="margin: 20px 0 10px;">Delivered Materials</h3>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Weight (KG)</th>
                  <th>Bags</th>
                  <th>Batch / Lot</th>
                  <th>Remarks</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedGrn.items">
                  <td>{{ item.productName }} <span class="mono text-dim">({{ item.productCode }})</span></td>
                  <td class="font-bold">{{ item.receivedQty }} {{ item.unitCode }}</td>
                  <td>{{ item.receivedBags ? (item.receivedBags + ' Bags') : '-' }}</td>
                  <td><span class="mono-badge">{{ item.batchNumber || '-' }}</span></td>
                  <td>{{ item.remarks || '-' }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" (click)="selectedGrn = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container { display: flex; flex-direction: column; gap: 20px; }
    .page-header { display: flex; justify-content: space-between; align-items: center; }
    .page-title { font-size: 1.75rem; font-weight: 700; color: #fff; margin: 0; }
    .page-subtitle { color: var(--text-muted); font-size: 0.875rem; margin-top: 4px; }
    .filter-toolbar { padding: 14px 20px; display: flex; gap: 16px; align-items: center; }
    .filter-group { display: flex; gap: 12px; flex-wrap: wrap; }
    .table-card { padding: 0; overflow: hidden; }
    .data-table { width: 100%; border-collapse: collapse; text-align: left; }
    .data-table th, .data-table td { padding: 14px 18px; border-bottom: 1px solid var(--border-color); }
    .data-table th { background: rgba(255, 255, 255, 0.02); font-size: 0.75rem; text-transform: uppercase; color: var(--text-dim); }
    .mono-badge { font-family: monospace; padding: 3px 8px; border-radius: 4px; background: rgba(255, 255, 255, 0.06); }
    .tag-bag { font-size: 0.75rem; color: #60a5fa; margin-left: 4px; }
    .status-badge { display: inline-block; padding: 4px 10px; border-radius: 12px; font-size: 0.75rem; font-weight: 600; }
    .status-draft { background: rgba(148, 163, 184, 0.2); color: #94a3b8; }
    .status-inspected { background: rgba(59, 130, 246, 0.2); color: #60a5fa; }
    .status-posted { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .status-cancelled { background: rgba(239, 68, 68, 0.2); color: #f87171; }

    .btn-icon { background: transparent; border: none; cursor: pointer; font-size: 1rem; padding: 4px 6px; border-radius: 4px; }
    .btn-icon:hover { background: rgba(255, 255, 255, 0.1); }
    .btn-icon.success:hover { background: rgba(16, 185, 129, 0.2); }
    .btn-icon.danger:hover { background: rgba(239, 68, 68, 0.2); }

    .modal-backdrop { position: fixed; inset: 0; background: rgba(0, 0, 0, 0.75); display: flex; align-items: center; justify-content: center; z-index: 1000; padding: 20px; }
    .modal-container { width: 100%; max-width: 600px; max-height: 90vh; display: flex; flex-direction: column; overflow-y: auto; }
    .modal-lg { max-width: 900px; }
    .modal-header { padding: 20px 24px; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid var(--border-color); }
    .modal-body { padding: 24px; }
    .modal-footer { padding: 16px 24px; display: flex; justify-content: flex-end; gap: 12px; border-top: 1px solid var(--border-color); }
    .form-row { display: flex; gap: 16px; margin-bottom: 16px; }
    .col-6 { flex: 1; }
    .col-4 { flex: 1; }
    .line-items-section { background: rgba(0, 0, 0, 0.2); border: 1px solid var(--border-color); border-radius: 8px; padding: 16px; margin-top: 16px; }
    .section-title-bar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; }
    .items-table { width: 100%; border-collapse: collapse; }
    .items-table th, .items-table td { padding: 8px 6px; font-size: 0.8125rem; }
    .info-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 12px; background: rgba(255, 255, 255, 0.02); padding: 16px; border-radius: 8px; }
    .info-label { color: var(--text-dim); font-size: 0.8125rem; margin-right: 6px; }
    .loading-state, .empty-state { padding: 48px; text-align: center; }
    .empty-icon { font-size: 2.5rem; margin-bottom: 12px; }
    .spinner { width: 32px; height: 32px; border: 3px solid rgba(255, 255, 255, 0.1); border-top-color: var(--accent); border-radius: 50%; animation: spin 1s infinite linear; margin: 0 auto 16px; }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class GoodsReceiptsComponent implements OnInit {
  private readonly procurementService = inject(ProcurementService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly receipts = signal<GoodsReceipt[]>([]);
  readonly suppliers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly filteredWarehouses = signal<Warehouse[]>([]);
  readonly products = signal<Product[]>([]);
  readonly openPurchaseOrders = signal<PurchaseOrder[]>([]);

  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  statusFilter: number | null = null;
  warehouseFilter: string | null = null;
  isModalOpen = signal<boolean>(false);
  isSaving = false;
  selectedGrn: GoodsReceipt | null = null;
  inspectingGrn: GoodsReceipt | null = null;
  inspectorName = '';
  inspectionNotes = '';

  newReceipt: {
    branchId: string;
    warehouseId: string;
    supplierId: string;
    purchaseOrderId?: string;
    receivedDate: string;
    challanNumber: string;
    vehicleNumber: string;
    notes: string;
  } = {
    branchId: '',
    warehouseId: '',
    supplierId: '',
    purchaseOrderId: undefined,
    receivedDate: new Date().toISOString().substring(0, 10),
    challanNumber: '',
    vehicleNumber: '',
    notes: ''
  };

  receiptItems: ReceiptItemForm[] = [];

  readonly canCreate = () => this.authService.hasPermission('GRN_CREATE');
  readonly canPost = () => this.authService.hasPermission('GRN_POST');

  ngOnInit(): void {
    this.loadReceipts();
    this.loadDropdowns();
  }

  loadReceipts(): void {
    this.isLoading.set(true);
    this.procurementService.getReceipts(undefined, this.warehouseFilter || undefined, this.statusFilter || undefined).subscribe({
      next: res => {
        this.receipts.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load goods receipts');
        this.isLoading.set(false);
      }
    });
  }

  loadDropdowns(): void {
    this.masterDataService.getParties(undefined, 2).subscribe(res => {
      this.suppliers.set(res.data || []);
    });
    this.masterDataService.getBranches().subscribe(res => {
      this.branches.set(res.data || []);
      if (this.branches().length > 0) {
        this.onBranchChanged();
      }
    });
    this.masterDataService.getWarehouses().subscribe(res => {
      this.warehouses.set(res.data || []);
      this.onBranchChanged();
    });
    this.masterDataService.getProducts().subscribe(res => {
      this.products.set(res.data || []);
    });
    this.procurementService.getOrders(undefined, 3).subscribe(res => { // Approved POs
      this.openPurchaseOrders.set(res.data || []);
    });
  }

  onBranchChanged(): void {
    if (!this.newReceipt.branchId && this.branches().length > 0) {
      this.newReceipt.branchId = this.branches()[0].id;
    }
    const filtered = this.warehouses().filter(w => w.branchId === this.newReceipt.branchId);
    this.filteredWarehouses.set(filtered);
    if (filtered.length > 0) {
      this.newReceipt.warehouseId = filtered[0].id;
    }
  }

  openCreateModal(): void {
    this.newReceipt = {
      branchId: this.branches().length > 0 ? this.branches()[0].id : '',
      warehouseId: '',
      supplierId: this.suppliers().length > 0 ? this.suppliers()[0].id : '',
      purchaseOrderId: undefined,
      receivedDate: new Date().toISOString().substring(0, 10),
      challanNumber: '',
      vehicleNumber: '',
      notes: ''
    };
    this.onBranchChanged();
    this.receiptItems = [];
    this.addLineItem();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    const factor = firstProd?.conversionFactor || 25;
    const item: ReceiptItemForm = {
      productId: firstProd?.id || '',
      receivedQty: 1000,
      unitCode: firstProd?.baseUnitCode || 'KG',
      receivedBags: Math.round(1000 / factor),
      batchNumber: '',
      remarks: ''
    };
    this.receiptItems.push(item);
  }

  removeLineItem(index: number): void {
    this.receiptItems.splice(index, 1);
  }

  onProductSelected(item: ReceiptItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    if (prod) {
      item.unitCode = prod.baseUnitCode;
      const factor = prod.conversionFactor || 25;
      item.receivedBags = Math.round(item.receivedQty / factor);
    }
  }

  onWeightInput(item: ReceiptItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    const factor = prod?.conversionFactor || 25;
    if (factor > 0) {
      item.receivedBags = Math.round(item.receivedQty / factor);
    }
  }

  onBagsInput(item: ReceiptItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    const factor = prod?.conversionFactor || 25;
    if (factor > 0 && item.receivedBags) {
      item.receivedQty = item.receivedBags * factor;
    }
  }

  saveReceipt(): void {
    if (!this.newReceipt.branchId || !this.newReceipt.warehouseId || !this.newReceipt.supplierId || this.receiptItems.length === 0) {
      this.errorMessage.set('Please fill all required fields and add at least one material.');
      return;
    }

    this.isSaving = true;
    const req: CreateGoodsReceiptRequest = {
      branchId: this.newReceipt.branchId,
      warehouseId: this.newReceipt.warehouseId,
      supplierId: this.newReceipt.supplierId,
      purchaseOrderId: this.newReceipt.purchaseOrderId || undefined,
      receivedDate: new Date(this.newReceipt.receivedDate).toISOString(),
      challanNumber: this.newReceipt.challanNumber,
      vehicleNumber: this.newReceipt.vehicleNumber,
      notes: this.newReceipt.notes,
      items: this.receiptItems.map(i => ({
        productId: i.productId,
        receivedQty: i.receivedQty,
        unitCode: i.unitCode,
        receivedBags: i.receivedBags,
        batchNumber: i.batchNumber,
        remarks: i.remarks
      }))
    };

    this.procurementService.createReceipt(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Goods receipt created successfully.');
        this.loadReceipts();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save goods receipt');
      }
    });
  }

  openInspectModal(grn: GoodsReceipt): void {
    this.inspectingGrn = grn;
    this.inspectorName = 'QC Lead';
    this.inspectionNotes = 'Material quality, weight, and packaging verified standard.';
  }

  submitInspection(): void {
    if (!this.inspectingGrn) return;
    this.procurementService.inspectReceipt(this.inspectingGrn.id, {
      inspectedBy: this.inspectorName,
      inspectionNotes: this.inspectionNotes
    }).subscribe({
      next: () => {
        this.successMessage.set(`GRN ${this.inspectingGrn?.grnNumber} marked as inspected.`);
        this.inspectingGrn = null;
        this.loadReceipts();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Inspection failed')
    });
  }

  postReceipt(grn: GoodsReceipt): void {
    if (!confirm(`Are you sure you want to post ${grn.grnNumber}? This will immediately commit ${grn.items.reduce((acc, i) => acc + i.receivedQty, 0)} KG to the inventory ledger and lock the document.`)) {
      return;
    }

    this.procurementService.postReceipt(grn.id).subscribe({
      next: () => {
        this.successMessage.set(`GRN ${grn.grnNumber} posted successfully. Stock ledger updated!`);
        this.loadReceipts();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Post failed')
    });
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-inspected';
      case 3: return 'status-posted';
      case 4: return 'status-cancelled';
      default: return 'status-draft';
    }
  }
}
