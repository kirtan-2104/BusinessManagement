import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ProcurementService } from '../../core/services/procurement.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { PurchaseOrder, PurchaseOrderStatus, CreatePurchaseOrderRequest, CreatePurchaseOrderItemRequest } from '../../core/models/procurement.models';
import { Party, Product, Branch } from '../../core/models/master-data.models';

interface OrderItemForm {
  productId: string;
  orderedQty: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  lineTotal: number;
}

@Component({
  selector: 'app-purchase-orders',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Purchase Orders</h1>
          <p class="page-subtitle">Manage procurement orders, approvals, and supplier fulfillment tracking</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canCreate()" class="btn btn-primary" (click)="openCreateModal()" id="btn-create-po">
            <span>+ Create Purchase Order</span>
          </button>
        </div>
      </div>

      <!-- Filters & Stats Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadOrders()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Submitted</option>
            <option [ngValue]="3">Approved</option>
            <option [ngValue]="4">Partially Received</option>
            <option [ngValue]="5">Received</option>
            <option [ngValue]="6">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="supplierFilter" (change)="loadOrders()" id="select-supplier-filter">
            <option [ngValue]="null">All Suppliers</option>
            <option *ngFor="let s of suppliers()" [ngValue]="s.id">{{ s.name }}</option>
          </select>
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
      <div class="glass-panel table-card">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading purchase orders...</p>
        </div>

        <div *ngIf="!isLoading() && orders().length === 0" class="empty-state">
          <div class="empty-icon">🛒</div>
          <h3>No purchase orders found</h3>
          <p>Create a purchase order to start tracking procurement from raw material suppliers.</p>
        </div>

        <div *ngIf="!isLoading() && orders().length > 0" class="table-responsive">
          <table class="data-table">
            <thead>
              <tr>
                <th>PO Number</th>
                <th>Supplier</th>
                <th>Branch</th>
                <th>Order Date</th>
                <th>Items</th>
                <th>Total (INR)</th>
                <th>Status</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let po of orders()">
                <td>
                  <span class="mono-badge font-bold">{{ po.orderNumber }}</span>
                </td>
                <td>
                  <div class="cell-main">{{ po.supplierName }}</div>
                </td>
                <td>
                  <div class="cell-sub">{{ po.branchName }}</div>
                </td>
                <td>{{ po.orderDate | date:'mediumDate' }}</td>
                <td>
                  <span class="badge badge-dim">{{ po.items.length }} lines</span>
                </td>
                <td>
                  <span class="font-bold text-highlight">₹{{ po.totalAmount | number:'1.2-2' }}</span>
                </td>
                <td>
                  <span class="status-badge" [ngClass]="getStatusClass(po.status)">
                    {{ po.statusName }}
                  </span>
                </td>
                <td class="text-right actions-cell">
                  <!-- Submit Action -->
                  <button *ngIf="po.status === 1 && canCreate()" class="btn-icon" (click)="submitOrder(po)" title="Submit for Approval">
                    📤
                  </button>
                  <!-- Approve Action -->
                  <button *ngIf="(po.status === 1 || po.status === 2) && canApprove()" class="btn-icon success" (click)="approveOrder(po)" title="Approve Order">
                    ✅
                  </button>
                  <!-- View Details Action -->
                  <button class="btn-icon" (click)="viewDetails(po)" title="View Details">
                    👁️
                  </button>
                  <!-- Cancel Action -->
                  <button *ngIf="(po.status === 1 || po.status === 2 || po.status === 3) && canCreate()" class="btn-icon danger" (click)="cancelOrder(po)" title="Cancel Order">
                    ❌
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Create PO Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2>Create Purchase Order</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveOrder()" class="modal-body">
            <div class="form-row">
              <div class="form-group col-6">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newOrder.branchId" name="branchId" required>
                  <option value="" disabled>Select Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }} ({{ b.code }})</option>
                </select>
              </div>

              <div class="form-group col-6">
                <label>Supplier *</label>
                <select class="form-control" [(ngModel)]="newOrder.supplierId" name="supplierId" required>
                  <option value="" disabled>Select Supplier</option>
                  <option *ngFor="let s of suppliers()" [value]="s.id">{{ s.name }} ({{ s.code }})</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Order Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newOrder.orderDate" name="orderDate" required />
              </div>
              <div class="form-group col-6">
                <label>Expected Delivery Date</label>
                <input type="date" class="form-control" [(ngModel)]="newOrder.expectedDeliveryDate" name="expectedDeliveryDate" />
              </div>
            </div>

            <!-- Line Items Table -->
            <div class="line-items-section">
              <div class="section-title-bar">
                <h3>Order Line Items</h3>
                <button type="button" class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Item</button>
              </div>

              <table class="items-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 110px;">Qty</th>
                    <th style="width: 80px;">Unit</th>
                    <th style="width: 120px;">Price (₹)</th>
                    <th style="width: 80px;">Disc %</th>
                    <th style="width: 80px;">GST %</th>
                    <th style="width: 130px;">Total (₹)</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of orderItems; let i = index">
                    <td>
                      <select class="form-control form-control-sm" [(ngModel)]="item.productId" name="itemProduct_{{i}}" (change)="onProductSelected(item)" required>
                        <option value="" disabled>Select Product</option>
                        <option *ngFor="let p of products()" [value]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.orderedQty" name="itemQty_{{i}}" (input)="recalculateLine(item)" min="0.0001" step="any" required />
                    </td>
                    <td>
                      <input type="text" class="form-control form-control-sm mono" [(ngModel)]="item.unitCode" name="itemUnit_{{i}}" readonly />
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.unitPrice" name="itemPrice_{{i}}" (input)="recalculateLine(item)" min="0" step="0.01" required />
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.discountPercent" name="itemDisc_{{i}}" (input)="recalculateLine(item)" min="0" max="100" />
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.taxPercent" name="itemTax_{{i}}" (input)="recalculateLine(item)" min="0" max="100" />
                    </td>
                    <td>
                      <span class="mono font-bold">₹{{ item.lineTotal | number:'1.2-2' }}</span>
                    </td>
                    <td>
                      <button type="button" class="btn-icon danger" (click)="removeLineItem(i)" *ngIf="orderItems.length > 1">✕</button>
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Totals Summary -->
              <div class="order-summary-box">
                <div class="summary-line"><span>Sub Total:</span> <span>₹{{ orderSubTotal | number:'1.2-2' }}</span></div>
                <div class="summary-line"><span>Tax (GST):</span> <span>₹{{ orderTaxTotal | number:'1.2-2' }}</span></div>
                <div class="summary-line grand-total"><span>Grand Total:</span> <span>₹{{ orderGrandTotal | number:'1.2-2' }}</span></div>
              </div>
            </div>

            <div class="form-group" style="margin-top: 15px;">
              <label>Notes / Terms</label>
              <textarea class="form-control" [(ngModel)]="newOrder.notes" name="notes" rows="2" placeholder="Payment terms, delivery instructions..."></textarea>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSaving || orderItems.length === 0">
                <span *ngIf="isSaving">Saving...</span>
                <span *ngIf="!isSaving">Save Purchase Order</span>
              </button>
            </div>
          </form>
        </div>
      </div>

      <!-- Detail Modal -->
      <div *ngIf="selectedPo" class="modal-backdrop" (click)="selectedPo = null">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <div>
              <h2>Purchase Order {{ selectedPo.orderNumber }}</h2>
              <span class="status-badge" [ngClass]="getStatusClass(selectedPo.status)">{{ selectedPo.statusName }}</span>
            </div>
            <button class="close-btn" (click)="selectedPo = null">✕</button>
          </div>

          <div class="modal-body">
            <div class="info-grid">
              <div><span class="info-label">Supplier:</span> {{ selectedPo.supplierName }}</div>
              <div><span class="info-label">Branch:</span> {{ selectedPo.branchName }}</div>
              <div><span class="info-label">Order Date:</span> {{ selectedPo.orderDate | date:'mediumDate' }}</div>
              <div><span class="info-label">Expected Date:</span> {{ selectedPo.expectedDeliveryDate ? (selectedPo.expectedDeliveryDate | date:'mediumDate') : 'N/A' }}</div>
            </div>

            <h3 style="margin: 20px 0 10px;">Line Items</h3>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Ordered Qty</th>
                  <th>Received Qty</th>
                  <th>Price</th>
                  <th>Tax</th>
                  <th>Total</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedPo.items">
                  <td>{{ item.productName }} <span class="mono text-dim">({{ item.productCode }})</span></td>
                  <td>{{ item.orderedQty }} {{ item.unitCode }}</td>
                  <td><span class="badge" [ngClass]="item.receivedQty >= item.orderedQty ? 'badge-success' : 'badge-dim'">{{ item.receivedQty }} {{ item.unitCode }}</span></td>
                  <td>₹{{ item.unitPrice | number:'1.2-2' }}</td>
                  <td>₹{{ item.taxAmount | number:'1.2-2' }}</td>
                  <td class="font-bold">₹{{ item.lineTotal | number:'1.2-2' }}</td>
                </tr>
              </tbody>
            </table>

            <div class="order-summary-box" style="margin-top: 15px;">
              <div class="summary-line"><span>Sub Total:</span> <span>₹{{ selectedPo.subTotal | number:'1.2-2' }}</span></div>
              <div class="summary-line"><span>Tax (GST):</span> <span>₹{{ selectedPo.totalTaxAmount | number:'1.2-2' }}</span></div>
              <div class="summary-line grand-total"><span>Grand Total:</span> <span>₹{{ selectedPo.totalAmount | number:'1.2-2' }}</span></div>
            </div>
          </div>

          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" (click)="selectedPo = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: #fff;
      margin: 0;
    }
    .page-subtitle {
      color: var(--text-muted);
      font-size: 0.875rem;
      margin-top: 4px;
    }
    .filter-toolbar {
      padding: 14px 20px;
      display: flex;
      gap: 16px;
      align-items: center;
    }
    .filter-group {
      display: flex;
      gap: 12px;
      flex-wrap: wrap;
    }
    .table-card {
      padding: 0;
      overflow: hidden;
    }
    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
    }
    .data-table th, .data-table td {
      padding: 14px 18px;
      border-bottom: 1px solid var(--border-color);
    }
    .data-table th {
      background: rgba(255, 255, 255, 0.02);
      font-size: 0.75rem;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-dim);
    }
    .mono-badge {
      font-family: monospace;
      padding: 3px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.06);
    }
    .status-badge {
      display: inline-block;
      padding: 4px 10px;
      border-radius: 12px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .status-draft { background: rgba(148, 163, 184, 0.2); color: #94a3b8; }
    .status-submitted { background: rgba(59, 130, 246, 0.2); color: #60a5fa; }
    .status-approved { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .status-partially { background: rgba(245, 158, 11, 0.2); color: #fbbf24; }
    .status-received { background: rgba(99, 102, 241, 0.2); color: #818cf8; }
    .status-cancelled { background: rgba(239, 68, 68, 0.2); color: #f87171; }

    .btn-icon {
      background: transparent;
      border: none;
      cursor: pointer;
      font-size: 1rem;
      padding: 4px 6px;
      border-radius: 4px;
      transition: background 0.15s;
    }
    .btn-icon:hover { background: rgba(255, 255, 255, 0.1); }
    .btn-icon.success:hover { background: rgba(16, 185, 129, 0.2); }
    .btn-icon.danger:hover { background: rgba(239, 68, 68, 0.2); }

    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.75);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 20px;
    }
    .modal-container {
      width: 100%;
      max-width: 600px;
      max-height: 90vh;
      display: flex;
      flex-direction: column;
      overflow-y: auto;
    }
    .modal-lg { max-width: 900px; }
    .modal-header {
      padding: 20px 24px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid var(--border-color);
    }
    .modal-body { padding: 24px; }
    .modal-footer {
      padding: 16px 24px;
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      border-top: 1px solid var(--border-color);
    }
    .form-row {
      display: flex;
      gap: 16px;
      margin-bottom: 16px;
    }
    .col-6 { flex: 1; }
    .line-items-section {
      background: rgba(0, 0, 0, 0.2);
      border: 1px solid var(--border-color);
      border-radius: 8px;
      padding: 16px;
      margin-top: 16px;
    }
    .section-title-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 12px;
    }
    .items-table {
      width: 100%;
      border-collapse: collapse;
    }
    .items-table th, .items-table td {
      padding: 8px 6px;
      font-size: 0.8125rem;
    }
    .order-summary-box {
      width: 260px;
      margin-left: auto;
      margin-top: 16px;
      display: flex;
      flex-direction: column;
      gap: 6px;
      font-size: 0.875rem;
    }
    .summary-line {
      display: flex;
      justify-content: space-between;
      color: var(--text-muted);
    }
    .grand-total {
      font-size: 1.05rem;
      font-weight: 700;
      color: #fff;
      border-top: 1px solid var(--border-color);
      padding-top: 6px;
    }
    .info-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 12px;
      background: rgba(255, 255, 255, 0.02);
      padding: 16px;
      border-radius: 8px;
    }
    .info-label {
      color: var(--text-dim);
      font-size: 0.8125rem;
      margin-right: 6px;
    }
    .loading-state, .empty-state {
      padding: 48px;
      text-align: center;
    }
    .empty-icon { font-size: 2.5rem; margin-bottom: 12px; }
    .spinner {
      width: 32px;
      height: 32px;
      border: 3px solid rgba(255, 255, 255, 0.1);
      border-top-color: var(--accent);
      border-radius: 50%;
      animation: spin 1s infinite linear;
      margin: 0 auto 16px;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class PurchaseOrdersComponent implements OnInit {
  private readonly procurementService = inject(ProcurementService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly orders = signal<PurchaseOrder[]>([]);
  readonly suppliers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly products = signal<Product[]>([]);
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  statusFilter: number | null = null;
  supplierFilter: string | null = null;
  isModalOpen = signal<boolean>(false);
  isSaving = false;
  selectedPo: PurchaseOrder | null = null;

  newOrder = {
    branchId: '',
    supplierId: '',
    orderDate: new Date().toISOString().substring(0, 10),
    expectedDeliveryDate: '',
    currency: 'INR',
    notes: ''
  };

  orderItems: OrderItemForm[] = [];
  orderSubTotal = 0;
  orderTaxTotal = 0;
  orderGrandTotal = 0;

  readonly canCreate = () => this.authService.hasPermission('PURCHASE_CREATE');
  readonly canApprove = () => this.authService.hasPermission('PURCHASE_APPROVE');

  ngOnInit(): void {
    this.loadOrders();
    this.loadDropdowns();
  }

  loadOrders(): void {
    this.isLoading.set(true);
    this.procurementService.getOrders(this.supplierFilter || undefined, this.statusFilter || undefined).subscribe({
      next: res => {
        this.orders.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load purchase orders');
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
    });
    this.masterDataService.getProducts().subscribe(res => {
      this.products.set(res.data || []);
    });
  }

  openCreateModal(): void {
    this.newOrder = {
      branchId: this.branches().length > 0 ? this.branches()[0].id : '',
      supplierId: this.suppliers().length > 0 ? this.suppliers()[0].id : '',
      orderDate: new Date().toISOString().substring(0, 10),
      expectedDeliveryDate: '',
      currency: 'INR',
      notes: ''
    };
    this.orderItems = [];
    this.addLineItem();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    const item: OrderItemForm = {
      productId: firstProd?.id || '',
      orderedQty: 1000,
      unitCode: firstProd?.baseUnitCode || 'KG',
      unitPrice: firstProd?.purchasePrice || 100,
      discountPercent: 0,
      taxPercent: firstProd?.gstRatePercent || 18,
      lineTotal: 0
    };
    this.recalculateLine(item);
    this.orderItems.push(item);
    this.recalculateAll();
  }

  removeLineItem(index: number): void {
    this.orderItems.splice(index, 1);
    this.recalculateAll();
  }

  onProductSelected(item: OrderItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    if (prod) {
      item.unitCode = prod.baseUnitCode;
      item.unitPrice = prod.purchasePrice;
      item.taxPercent = prod.gstRatePercent;
      this.recalculateLine(item);
      this.recalculateAll();
    }
  }

  recalculateLine(item: OrderItemForm): void {
    const gross = (item.orderedQty || 0) * (item.unitPrice || 0);
    const disc = gross * ((item.discountPercent || 0) / 100);
    const taxable = gross - disc;
    const tax = taxable * ((item.taxPercent || 0) / 100);
    item.lineTotal = taxable + tax;
    this.recalculateAll();
  }

  recalculateAll(): void {
    let sub = 0;
    let tax = 0;
    for (const item of this.orderItems) {
      const gross = (item.orderedQty || 0) * (item.unitPrice || 0);
      const disc = gross * ((item.discountPercent || 0) / 100);
      const taxable = gross - disc;
      sub += taxable;
      tax += taxable * ((item.taxPercent || 0) / 100);
    }
    this.orderSubTotal = sub;
    this.orderTaxTotal = tax;
    this.orderGrandTotal = sub + tax;
  }

  saveOrder(): void {
    if (!this.newOrder.branchId || !this.newOrder.supplierId || this.orderItems.length === 0) {
      this.errorMessage.set('Please fill all required fields and add at least one item.');
      return;
    }

    this.isSaving = true;
    const req: CreatePurchaseOrderRequest = {
      branchId: this.newOrder.branchId,
      supplierId: this.newOrder.supplierId,
      orderDate: new Date(this.newOrder.orderDate).toISOString(),
      expectedDeliveryDate: this.newOrder.expectedDeliveryDate ? new Date(this.newOrder.expectedDeliveryDate).toISOString() : undefined,
      currency: this.newOrder.currency,
      notes: this.newOrder.notes,
      items: this.orderItems.map(i => ({
        productId: i.productId,
        orderedQty: i.orderedQty,
        unitCode: i.unitCode,
        unitPrice: i.unitPrice,
        discountPercent: i.discountPercent,
        taxPercent: i.taxPercent
      }))
    };

    this.procurementService.createOrder(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Purchase order created successfully.');
        this.loadOrders();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save purchase order');
      }
    });
  }

  submitOrder(po: PurchaseOrder): void {
    this.procurementService.submitOrder(po.id).subscribe({
      next: () => {
        this.successMessage.set(`Order ${po.orderNumber} submitted for approval.`);
        this.loadOrders();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Submit failed')
    });
  }

  approveOrder(po: PurchaseOrder): void {
    this.procurementService.approveOrder(po.id).subscribe({
      next: () => {
        this.successMessage.set(`Order ${po.orderNumber} approved successfully.`);
        this.loadOrders();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Approve failed')
    });
  }

  cancelOrder(po: PurchaseOrder): void {
    const reason = prompt(`Enter reason for cancelling order ${po.orderNumber}:`);
    if (!reason) return;

    this.procurementService.cancelOrder(po.id, reason).subscribe({
      next: () => {
        this.successMessage.set(`Order ${po.orderNumber} cancelled.`);
        this.loadOrders();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Cancel failed')
    });
  }

  viewDetails(po: PurchaseOrder): void {
    this.selectedPo = po;
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-submitted';
      case 3: return 'status-approved';
      case 4: return 'status-partially';
      case 5: return 'status-received';
      case 6: return 'status-cancelled';
      default: return 'status-draft';
    }
  }
}
