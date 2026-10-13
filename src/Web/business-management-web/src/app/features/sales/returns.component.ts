import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import {
  SalesReturn,
  SalesReturnStatus,
  CreateSalesReturnRequest,
  CreateSalesReturnItemRequest
} from '../../core/models/sales.models';
import { Party, Product, Branch, Warehouse } from '../../core/models/master-data.models';

interface ReturnItemForm {
  productId: string;
  returnQty: number;
  unitCode: string;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  unitPrice: number;
  taxPercent: number;
  creditAmount: number;
  batchNumber?: string;
}

@Component({
  selector: 'app-sales-returns',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Sales Returns & Credit Notes</h1>
          <p class="page-subtitle">Customer returns, stock reversal restoration to godown, and credit adjustments</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-sr">
            <span>+ Create Sales Return</span>
          </button>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadReturns()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Completed</option>
            <option [ngValue]="3">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="customerFilter" (change)="loadReturns()" id="select-customer-filter">
            <option [ngValue]="null">All Customers</option>
            <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }}</option>
          </select>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
        <button class="close-btn" (click)="errorMessage.set(null)">×</button>
      </div>
      <div *ngIf="successMessage()" class="alert alert-success" style="margin-bottom: 20px;">
        {{ successMessage() }}
        <button class="close-btn" (click)="successMessage.set(null)">×</button>
      </div>

      <!-- Table Panel -->
      <div class="glass-panel table-container">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading sales returns...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table">
          <thead>
            <tr>
              <th>Return #</th>
              <th>Date</th>
              <th>Customer</th>
              <th>Restocking Godown</th>
              <th>Reason</th>
              <th>Credit Amount</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let r of returns()">
              <td>
                <span class="font-mono text-bold">{{ r.returnNumber }}</span>
              </td>
              <td>{{ r.returnDate | date:'mediumDate' }}</td>
              <td>{{ r.customerName || 'N/A' }}</td>
              <td>{{ r.warehouseName || 'N/A' }}</td>
              <td>{{ r.reason }}</td>
              <td>
                <strong style="color: var(--secondary);">₹{{ r.totalCreditAmount | number:'1.2-2' }}</strong>
              </td>
              <td>
                <span class="badge" [ngClass]="getStatusClass(r.status)">
                  {{ r.statusName }}
                </span>
              </td>
              <td>
                <div class="action-buttons">
                  <button class="btn-icon" (click)="viewDetails(r)" title="View Details">👁️</button>
                  <button *ngIf="r.status === 1" class="btn btn-sm btn-success" (click)="completeReturn(r)" title="Complete & Restock">
                    Complete
                  </button>
                  <button *ngIf="r.status === 1" class="btn btn-sm btn-danger" (click)="cancelReturn(r)" title="Cancel">
                    Cancel
                  </button>
                </div>
              </td>
            </tr>
            <tr *ngIf="returns().length === 0">
              <td colspan="8" class="empty-state">No sales returns found.</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Create Return Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Create Sales Return Note</h3>
            <button class="close-btn" (click)="closeModal()">×</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newReturn.branchId" (change)="onBranchChanged()">
                  <option *ngFor="let b of branches()" [ngValue]="b.id">{{ b.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Destination Godown (Restock) *</label>
                <select class="form-control" [(ngModel)]="newReturn.warehouseId">
                  <option *ngFor="let w of filteredWarehouses()" [ngValue]="w.id">{{ w.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Customer *</label>
                <select class="form-control" [(ngModel)]="newReturn.customerId">
                  <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Return Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newReturn.returnDate" />
              </div>

              <div class="form-group">
                <label>Return Reason *</label>
                <input type="text" class="form-control" [(ngModel)]="newReturn.reason" placeholder="e.g. Defective grade / Customer rejection" />
              </div>

              <div class="form-group">
                <label>Notes</label>
                <input type="text" class="form-control" [(ngModel)]="newReturn.notes" placeholder="Inspection remarks..." />
              </div>
            </div>

            <!-- Line Items -->
            <div class="line-items-section" style="margin-top: 24px;">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px;">
                <h4 style="margin: 0;">Returned Items (Restocked Inventory)</h4>
                <button class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Item</button>
              </div>

              <table class="data-table compact-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 100px;">Return Qty *</th>
                    <th style="width: 70px;">Unit</th>
                    <th style="width: 100px;">Bags</th>
                    <th style="width: 110px;">Unit Price (₹)</th>
                    <th style="width: 80px;">GST %</th>
                    <th style="width: 120px;">Credit Total</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of returnItems; let i = index">
                    <td>
                      <select class="form-control" [(ngModel)]="item.productId" (change)="onProductSelected(item)">
                        <option *ngFor="let p of products()" [ngValue]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.returnQty" (input)="recalculateLine(item)" min="0.01" step="0.01" />
                    </td>
                    <td>
                      <input type="text" class="form-control" [(ngModel)]="item.unitCode" readonly />
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.secondaryQty" placeholder="Bags" />
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.unitPrice" (input)="recalculateLine(item)" min="0" step="0.01" />
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.taxPercent" (input)="recalculateLine(item)" min="0" max="28" />
                    </td>
                    <td>
                      <strong style="color: var(--secondary);">₹{{ item.creditAmount | number:'1.2-2' }}</strong>
                    </td>
                    <td>
                      <button class="btn-icon text-danger" (click)="removeLineItem(i)" [disabled]="returnItems.length === 1">×</button>
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Totals summary -->
              <div class="totals-summary" style="margin-top: 16px; display: flex; justify-content: flex-end;">
                <div class="glass-panel" style="padding: 12px 24px; min-width: 280px; text-align: right;">
                  <div>Subtotal: <strong>₹{{ totalSub | number:'1.2-2' }}</strong></div>
                  <div>Tax Credit: <strong>₹{{ totalTax | number:'1.2-2' }}</strong></div>
                  <div style="font-size: 18px; margin-top: 8px; border-top: 1px solid var(--border-color); padding-top: 8px;">
                    Total Credit Note: <strong style="color: var(--secondary);">₹{{ totalCredit | number:'1.2-2' }}</strong>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-ghost" (click)="closeModal()" [disabled]="isSaving">Cancel</button>
            <button class="btn btn-primary" (click)="saveReturn()" [disabled]="isSaving" id="btn-save-sr">
              {{ isSaving ? 'Saving...' : 'Create Sales Return' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedReturn" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Return Details - {{ selectedReturn.returnNumber }}</h3>
            <button class="close-btn" (click)="selectedReturn = null">×</button>
          </div>

          <div class="modal-body">
            <div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; margin-bottom: 20px;">
              <div><strong>Customer:</strong> {{ selectedReturn.customerName }}</div>
              <div><strong>Restocking Godown:</strong> {{ selectedReturn.warehouseName }}</div>
              <div><strong>Return Date:</strong> {{ selectedReturn.returnDate | date:'mediumDate' }}</div>
              <div><strong>Status:</strong> <span class="badge" [ngClass]="getStatusClass(selectedReturn.status)">{{ selectedReturn.statusName }}</span></div>
              <div style="grid-column: span 4;"><strong>Reason:</strong> {{ selectedReturn.reason }}</div>
            </div>

            <h4>Restocked Items</h4>
            <table class="data-table compact-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Quantity</th>
                  <th>Unit</th>
                  <th>Bags</th>
                  <th>Price</th>
                  <th>Credit Amount</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedReturn.items">
                  <td>{{ item.productName }} ({{ item.productCode }})</td>
                  <td><strong>{{ item.returnQty | number:'1.2-2' }}</strong></td>
                  <td>{{ item.unitCode }}</td>
                  <td>{{ item.secondaryQty || '-' }}</td>
                  <td>₹{{ item.unitPrice | number:'1.2-2' }}</td>
                  <td>₹{{ item.creditAmount | number:'1.2-2' }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="selectedReturn = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class ReturnsComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);

  readonly returns = signal<SalesReturn[]>([]);
  readonly customers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly products = signal<Product[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  statusFilter: SalesReturnStatus | null = null;
  customerFilter: string | null = null;

  isModalOpen = signal(false);
  isSaving = false;
  selectedReturn: SalesReturn | null = null;

  newReturn: any = {
    branchId: '',
    warehouseId: '',
    customerId: '',
    returnDate: new Date().toISOString().substring(0, 10),
    reason: '',
    notes: ''
  };

  returnItems: ReturnItemForm[] = [];
  totalSub = 0;
  totalTax = 0;
  totalCredit = 0;

  ngOnInit(): void {
    this.loadDropdowns();
    this.loadReturns();
  }

  loadReturns(): void {
    this.isLoading.set(true);
    this.salesService.getReturns(this.customerFilter || undefined, undefined, this.statusFilter || undefined).subscribe({
      next: res => {
        this.returns.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load sales returns');
        this.isLoading.set(false);
      }
    });
  }

  loadDropdowns(): void {
    this.masterDataService.getParties(undefined, 1).subscribe(res => {
      this.customers.set(res.data || []);
    });
    this.masterDataService.getBranches().subscribe(res => {
      this.branches.set(res.data || []);
    });
    this.masterDataService.getWarehouses().subscribe(res => {
      this.warehouses.set(res.data || []);
    });
    this.masterDataService.getProducts().subscribe(res => {
      this.products.set(res.data || []);
    });
  }

  filteredWarehouses(): Warehouse[] {
    if (!this.newReturn.branchId) return this.warehouses();
    return this.warehouses().filter(w => w.branchId === this.newReturn.branchId);
  }

  onBranchChanged(): void {
    const list = this.filteredWarehouses();
    this.newReturn.warehouseId = list.length > 0 ? list[0].id : '';
  }

  openCreateModal(): void {
    const bId = this.branches().length > 0 ? this.branches()[0].id : '';
    this.newReturn = {
      branchId: bId,
      warehouseId: '',
      customerId: this.customers().length > 0 ? this.customers()[0].id : '',
      returnDate: new Date().toISOString().substring(0, 10),
      reason: '',
      notes: ''
    };
    this.onBranchChanged();
    this.returnItems = [];
    this.addLineItem();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    const item: ReturnItemForm = {
      productId: firstProd?.id || '',
      returnQty: 10,
      unitCode: firstProd?.baseUnitCode || 'KG',
      secondaryQty: firstProd?.conversionFactor ? Math.round(10 / firstProd.conversionFactor) : undefined,
      secondaryUnitCode: firstProd?.secondaryUnitCode,
      unitPrice: firstProd?.sellingPrice || 150,
      taxPercent: firstProd?.gstRatePercent || 18,
      creditAmount: 0
    };
    this.recalculateLine(item);
    this.returnItems.push(item);
    this.recalculateAll();
  }

  removeLineItem(index: number): void {
    this.returnItems.splice(index, 1);
    this.recalculateAll();
  }

  onProductSelected(item: ReturnItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    if (prod) {
      item.unitCode = prod.baseUnitCode;
      item.unitPrice = prod.sellingPrice;
      item.taxPercent = prod.gstRatePercent;
      item.secondaryUnitCode = prod.secondaryUnitCode;
      if (prod.conversionFactor && item.returnQty) {
        item.secondaryQty = Math.round(item.returnQty / prod.conversionFactor);
      }
      this.recalculateLine(item);
      this.recalculateAll();
    }
  }

  recalculateLine(item: ReturnItemForm): void {
    const gross = (item.returnQty || 0) * (item.unitPrice || 0);
    const tax = gross * ((item.taxPercent || 0) / 100);
    item.creditAmount = gross + tax;
    this.recalculateAll();
  }

  recalculateAll(): void {
    let sub = 0;
    let tax = 0;
    for (const item of this.returnItems) {
      const gross = (item.returnQty || 0) * (item.unitPrice || 0);
      sub += gross;
      tax += gross * ((item.taxPercent || 0) / 100);
    }
    this.totalSub = sub;
    this.totalTax = tax;
    this.totalCredit = sub + tax;
  }

  saveReturn(): void {
    if (!this.newReturn.branchId || !this.newReturn.warehouseId || !this.newReturn.customerId || !this.newReturn.reason || this.returnItems.length === 0) {
      this.errorMessage.set('Please select branch, godown, customer, reason, and add items.');
      return;
    }

    this.isSaving = true;
    const req: CreateSalesReturnRequest = {
      branchId: this.newReturn.branchId,
      warehouseId: this.newReturn.warehouseId,
      customerId: this.newReturn.customerId,
      returnDate: new Date(this.newReturn.returnDate).toISOString(),
      reason: this.newReturn.reason,
      notes: this.newReturn.notes,
      items: this.returnItems.map(i => ({
        productId: i.productId,
        returnQty: i.returnQty,
        unitCode: i.unitCode,
        unitPrice: i.unitPrice,
        taxPercent: i.taxPercent,
        secondaryQty: i.secondaryQty,
        secondaryUnitCode: i.secondaryUnitCode
      }))
    };

    this.salesService.createReturn(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Sales return note created.');
        this.loadReturns();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save sales return');
      }
    });
  }

  completeReturn(r: SalesReturn): void {
    if (!confirm(`Complete return ${r.returnNumber}? This will restore the returned stock to warehouse ${r.warehouseName}.`)) {
      return;
    }

    this.salesService.completeReturn(r.id).subscribe({
      next: () => {
        this.successMessage.set(`Return ${r.returnNumber} completed and stock restored.`);
        this.loadReturns();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Completion failed')
    });
  }

  cancelReturn(r: SalesReturn): void {
    if (!confirm(`Cancel return ${r.returnNumber}?`)) return;

    this.salesService.cancelReturn(r.id).subscribe({
      next: () => {
        this.successMessage.set(`Return ${r.returnNumber} cancelled.`);
        this.loadReturns();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Cancel failed')
    });
  }

  viewDetails(r: SalesReturn): void {
    this.selectedReturn = r;
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-approved'; // Completed
      case 3: return 'status-cancelled'; // Cancelled
      default: return 'status-draft';
    }
  }
}
