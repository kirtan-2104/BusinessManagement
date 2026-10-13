import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import {
  SalesOrder,
  SalesOrderStatus,
  CreateSalesOrderRequest,
  CreateSalesOrderItemRequest,
  CustomerCreditStatus
} from '../../core/models/sales.models';
import { Party, Product, Branch } from '../../core/models/master-data.models';

interface OrderItemForm {
  productId: string;
  orderedQty: number;
  unitCode: string;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  lineTotal: number;
}

@Component({
  selector: 'app-sales-orders',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Sales Orders & Quotations</h1>
          <p class="page-subtitle">Commercial order management, credit compliance, and dual-unit fulfillment</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-so">
            <span>+ Create Sales Order</span>
          </button>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadOrders()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Confirmed</option>
            <option [ngValue]="3">Partially Delivered</option>
            <option [ngValue]="4">Delivered</option>
            <option [ngValue]="5">Partially Invoiced</option>
            <option [ngValue]="6">Invoiced</option>
            <option [ngValue]="7">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="customerFilter" (change)="loadOrders()" id="select-customer-filter">
            <option [ngValue]="null">All Customers</option>
            <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }}</option>
          </select>
        </div>

        <button *ngIf="customerFilter" class="btn btn-secondary" (click)="checkSelectedCustomerCredit()" id="btn-check-credit">
          Check Credit Status
        </button>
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

      <!-- Credit Check Banner if checked -->
      <div *ngIf="creditStatus()" class="glass-panel credit-banner" style="margin-bottom: 20px; padding: 16px; border-left: 4px solid var(--secondary);">
        <div style="display: flex; justify-content: space-between; align-items: center;">
          <div>
            <h4 style="margin: 0; color: var(--text-main);">Credit Status: {{ creditStatus()?.customerName }}</h4>
            <p style="margin: 4px 0 0 0; color: var(--text-muted); font-size: 13px;">
              Limit: <strong>₹{{ creditStatus()?.creditLimit | number:'1.2-2' }}</strong> |
              Outstanding Invoices: <strong>₹{{ creditStatus()?.totalOutstanding | number:'1.2-2' }}</strong> |
              Pending Orders: <strong>₹{{ creditStatus()?.pendingOrdersTotal | number:'1.2-2' }}</strong> |
              Total Exposure: <strong>₹{{ creditStatus()?.totalExposure | number:'1.2-2' }}</strong>
            </p>
          </div>
          <div>
            <span *ngIf="creditStatus()?.isLimitExceeded" class="badge badge-danger">LIMIT EXCEEDED</span>
            <span *ngIf="!creditStatus()?.isLimitExceeded" class="badge badge-success">
              Available Credit: ₹{{ creditStatus()?.availableCredit | number:'1.2-2' }}
            </span>
            <button class="btn btn-sm btn-ghost" (click)="creditStatus.set(null)" style="margin-left: 12px;">Dismiss</button>
          </div>
        </div>
      </div>

      <!-- Table Panel -->
      <div class="glass-panel table-container">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading sales orders...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table">
          <thead>
            <tr>
              <th>Order #</th>
              <th>Order Date</th>
              <th>Customer</th>
              <th>Branch</th>
              <th>Sub Total</th>
              <th>Tax</th>
              <th>Total Amount</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let order of orders()">
              <td>
                <span class="font-mono text-bold">{{ order.orderNumber }}</span>
              </td>
              <td>{{ order.orderDate | date:'mediumDate' }}</td>
              <td>{{ order.customerName || 'N/A' }}</td>
              <td>{{ order.branchName || 'N/A' }}</td>
              <td>₹{{ order.subTotal | number:'1.2-2' }}</td>
              <td>₹{{ order.totalTaxAmount | number:'1.2-2' }}</td>
              <td>
                <strong style="color: var(--primary);">₹{{ order.totalAmount | number:'1.2-2' }}</strong>
              </td>
              <td>
                <span class="badge" [ngClass]="getStatusClass(order.status)">
                  {{ order.statusName }}
                </span>
              </td>
              <td>
                <div class="action-buttons">
                  <button class="btn-icon" (click)="viewDetails(order)" title="View Details">
                    👁️
                  </button>
                  <button *ngIf="order.status === 1" class="btn btn-sm btn-success" (click)="confirmOrder(order)" title="Confirm Order">
                    Confirm
                  </button>
                  <button *ngIf="order.status === 1 || order.status === 2" class="btn btn-sm btn-danger" (click)="cancelOrder(order)" title="Cancel Order">
                    Cancel
                  </button>
                </div>
              </td>
            </tr>
            <tr *ngIf="orders().length === 0">
              <td colspan="9" class="empty-state">No sales orders found.</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Create Order Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Create Sales Order</h3>
            <button class="close-btn" (click)="closeModal()">×</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newOrder.branchId">
                  <option *ngFor="let b of branches()" [ngValue]="b.id">{{ b.name }} ({{ b.code }})</option>
                </select>
              </div>

              <div class="form-group">
                <label>Customer *</label>
                <select class="form-control" [(ngModel)]="newOrder.customerId" (change)="onCustomerSelectedInModal()">
                  <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }} ({{ c.code }})</option>
                </select>
              </div>

              <div class="form-group">
                <label>Order Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newOrder.orderDate" />
              </div>

              <div class="form-group">
                <label>Delivery Date</label>
                <input type="date" class="form-control" [(ngModel)]="newOrder.deliveryDate" />
              </div>

              <div class="form-group">
                <label>Currency</label>
                <input type="text" class="form-control" [(ngModel)]="newOrder.currency" />
              </div>

              <div class="form-group">
                <label>Notes</label>
                <input type="text" class="form-control" [(ngModel)]="newOrder.notes" placeholder="Delivery instructions, PO ref..." />
              </div>
            </div>

            <!-- Modal Credit Indicator -->
            <div *ngIf="modalCreditStatus()" class="alert alert-info" style="margin-top: 10px;">
              <strong>Customer Credit:</strong> Limit ₹{{ modalCreditStatus()?.creditLimit | number:'1.2-2' }} |
              Available: ₹{{ modalCreditStatus()?.availableCredit | number:'1.2-2' }}
              <span *ngIf="modalCreditStatus()?.isLimitExceeded" style="color: var(--danger); font-weight: bold; margin-left: 8px;">
                ⚠️ Credit limit already exceeded!
              </span>
            </div>

            <!-- Line Items Table -->
            <div class="line-items-section" style="margin-top: 24px;">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px;">
                <h4 style="margin: 0;">Order Line Items (Dual-Unit)</h4>
                <button class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Product</button>
              </div>

              <table class="data-table compact-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 100px;">Primary Qty</th>
                    <th style="width: 70px;">Unit</th>
                    <th style="width: 100px;">Bags / Sec Qty</th>
                    <th style="width: 110px;">Price (₹)</th>
                    <th style="width: 80px;">Disc %</th>
                    <th style="width: 80px;">Tax %</th>
                    <th style="width: 120px;">Line Total</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of orderItems; let i = index">
                    <td>
                      <select class="form-control" [(ngModel)]="item.productId" (change)="onProductSelected(item)">
                        <option *ngFor="let p of products()" [ngValue]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.orderedQty" (input)="recalculateLine(item)" min="0.01" step="0.01" />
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
                      <input type="number" class="form-control" [(ngModel)]="item.discountPercent" (input)="recalculateLine(item)" min="0" max="100" />
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.taxPercent" (input)="recalculateLine(item)" min="0" max="28" />
                    </td>
                    <td>
                      <strong style="color: var(--secondary);">₹{{ item.lineTotal | number:'1.2-2' }}</strong>
                    </td>
                    <td>
                      <button class="btn-icon text-danger" (click)="removeLineItem(i)" [disabled]="orderItems.length === 1">×</button>
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Totals summary -->
              <div class="totals-summary" style="margin-top: 16px; display: flex; justify-content: flex-end;">
                <div class="glass-panel" style="padding: 12px 24px; min-width: 280px; text-align: right;">
                  <div>Subtotal: <strong>₹{{ orderSubTotal | number:'1.2-2' }}</strong></div>
                  <div>Estimated GST: <strong>₹{{ orderTaxTotal | number:'1.2-2' }}</strong></div>
                  <div style="font-size: 18px; margin-top: 8px; border-top: 1px solid var(--border-color); padding-top: 8px;">
                    Grand Total: <strong style="color: var(--primary);">₹{{ orderGrandTotal | number:'1.2-2' }}</strong>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-ghost" (click)="closeModal()" [disabled]="isSaving">Cancel</button>
            <button class="btn btn-primary" (click)="saveOrder()" [disabled]="isSaving" id="btn-save-so">
              {{ isSaving ? 'Saving...' : 'Create Sales Order' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedOrder" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Order Details - {{ selectedOrder.orderNumber }}</h3>
            <button class="close-btn" (click)="selectedOrder = null">×</button>
          </div>

          <div class="modal-body">
            <div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; margin-bottom: 20px;">
              <div><strong>Customer:</strong> {{ selectedOrder.customerName }}</div>
              <div><strong>Branch:</strong> {{ selectedOrder.branchName }}</div>
              <div><strong>Order Date:</strong> {{ selectedOrder.orderDate | date:'mediumDate' }}</div>
              <div><strong>Status:</strong> <span class="badge" [ngClass]="getStatusClass(selectedOrder.status)">{{ selectedOrder.statusName }}</span></div>
            </div>

            <h4>Line Items & Fulfillment Progress</h4>
            <table class="data-table compact-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Ordered Qty</th>
                  <th>Delivered Qty</th>
                  <th>Invoiced Qty</th>
                  <th>Unit Price</th>
                  <th>Disc %</th>
                  <th>Tax</th>
                  <th>Line Total</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedOrder.items">
                  <td>{{ item.productName }} ({{ item.productCode }})</td>
                  <td>{{ item.orderedQty | number:'1.2-2' }} {{ item.unitCode }} <span *ngIf="item.secondaryQty">({{ item.secondaryQty }} {{ item.secondaryUnitCode }})</span></td>
                  <td>
                    <strong [style.color]="item.deliveredQty >= item.orderedQty ? 'var(--success)' : 'var(--warning)'">
                      {{ item.deliveredQty | number:'1.2-2' }}
                    </strong>
                  </td>
                  <td>
                    <strong [style.color]="item.invoicedQty >= item.orderedQty ? 'var(--success)' : 'var(--text-muted)'">
                      {{ item.invoicedQty | number:'1.2-2' }}
                    </strong>
                  </td>
                  <td>₹{{ item.unitPrice | number:'1.2-2' }}</td>
                  <td>{{ item.discountPercent }}%</td>
                  <td>₹{{ item.taxAmount | number:'1.2-2' }}</td>
                  <td>₹{{ item.lineTotal | number:'1.2-2' }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="selectedOrder = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class SalesOrdersComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);

  readonly orders = signal<SalesOrder[]>([]);
  readonly customers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly products = signal<Product[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly creditStatus = signal<CustomerCreditStatus | null>(null);
  readonly modalCreditStatus = signal<CustomerCreditStatus | null>(null);

  statusFilter: SalesOrderStatus | null = null;
  customerFilter: string | null = null;

  isModalOpen = signal(false);
  isSaving = false;
  selectedOrder: SalesOrder | null = null;

  newOrder: any = {
    branchId: '',
    customerId: '',
    orderDate: new Date().toISOString().substring(0, 10),
    deliveryDate: '',
    currency: 'INR',
    notes: ''
  };

  orderItems: OrderItemForm[] = [];
  orderSubTotal = 0;
  orderTaxTotal = 0;
  orderGrandTotal = 0;

  ngOnInit(): void {
    this.loadDropdowns();
    this.loadOrders();
  }

  loadOrders(): void {
    this.isLoading.set(true);
    this.salesService.getOrders(this.customerFilter || undefined, this.statusFilter || undefined).subscribe({
      next: res => {
        this.orders.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load sales orders');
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
    this.masterDataService.getProducts().subscribe(res => {
      this.products.set(res.data || []);
    });
  }

  checkSelectedCustomerCredit(): void {
    if (!this.customerFilter) return;
    this.salesService.getCustomerCreditStatus(this.customerFilter).subscribe({
      next: res => this.creditStatus.set(res.data),
      error: err => this.errorMessage.set(err?.error?.message || 'Failed to check customer credit')
    });
  }

  onCustomerSelectedInModal(): void {
    if (!this.newOrder.customerId) {
      this.modalCreditStatus.set(null);
      return;
    }
    this.salesService.getCustomerCreditStatus(this.newOrder.customerId).subscribe({
      next: res => this.modalCreditStatus.set(res.data),
      error: () => this.modalCreditStatus.set(null)
    });
  }

  openCreateModal(): void {
    this.newOrder = {
      branchId: this.branches().length > 0 ? this.branches()[0].id : '',
      customerId: this.customers().length > 0 ? this.customers()[0].id : '',
      orderDate: new Date().toISOString().substring(0, 10),
      deliveryDate: '',
      currency: 'INR',
      notes: ''
    };
    this.orderItems = [];
    this.addLineItem();
    this.onCustomerSelectedInModal();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    const item: OrderItemForm = {
      productId: firstProd?.id || '',
      orderedQty: 100,
      unitCode: firstProd?.baseUnitCode || 'KG',
      secondaryQty: firstProd?.conversionFactor ? Math.round(100 / firstProd.conversionFactor) : undefined,
      secondaryUnitCode: firstProd?.secondaryUnitCode,
      unitPrice: firstProd?.sellingPrice || 150,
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
      item.unitPrice = prod.sellingPrice;
      item.taxPercent = prod.gstRatePercent;
      item.secondaryUnitCode = prod.secondaryUnitCode;
      if (prod.conversionFactor && item.orderedQty) {
        item.secondaryQty = Math.round(item.orderedQty / prod.conversionFactor);
      }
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
    if (!this.newOrder.branchId || !this.newOrder.customerId || this.orderItems.length === 0) {
      this.errorMessage.set('Please select branch, customer and add at least one line item.');
      return;
    }

    this.isSaving = true;
    const req: CreateSalesOrderRequest = {
      branchId: this.newOrder.branchId,
      customerId: this.newOrder.customerId,
      orderDate: new Date(this.newOrder.orderDate).toISOString(),
      deliveryDate: this.newOrder.deliveryDate ? new Date(this.newOrder.deliveryDate).toISOString() : undefined,
      currency: this.newOrder.currency,
      notes: this.newOrder.notes,
      items: this.orderItems.map(i => ({
        productId: i.productId,
        orderedQty: i.orderedQty,
        unitCode: i.unitCode,
        unitPrice: i.unitPrice,
        discountPercent: i.discountPercent,
        taxPercent: i.taxPercent,
        secondaryQty: i.secondaryQty,
        secondaryUnitCode: i.secondaryUnitCode
      }))
    };

    this.salesService.createOrder(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Sales order created successfully.');
        this.loadOrders();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save sales order');
      }
    });
  }

  confirmOrder(order: SalesOrder): void {
    this.salesService.confirmOrder(order.id).subscribe({
      next: () => {
        this.successMessage.set(`Order ${order.orderNumber} confirmed successfully.`);
        this.loadOrders();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Order confirmation failed')
    });
  }

  cancelOrder(order: SalesOrder): void {
    const reason = prompt(`Enter cancellation reason for order ${order.orderNumber}:`);
    if (!reason) return;

    this.salesService.cancelOrder(order.id, reason).subscribe({
      next: () => {
        this.successMessage.set(`Order ${order.orderNumber} cancelled.`);
        this.loadOrders();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Order cancellation failed')
    });
  }

  viewDetails(order: SalesOrder): void {
    this.selectedOrder = order;
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-approved'; // Confirmed
      case 3: return 'status-partially'; // PartiallyDelivered
      case 4: return 'status-received'; // Delivered
      case 5: return 'status-submitted'; // PartiallyInvoiced
      case 6: return 'status-approved'; // Invoiced
      case 7: return 'status-cancelled'; // Cancelled
      default: return 'status-draft';
    }
  }
}
