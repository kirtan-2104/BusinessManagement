import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { DocumentsService } from '../../core/services/documents.service';
import {
  SalesInvoice,
  SalesInvoiceStatus,
  CreateSalesInvoiceRequest,
  CreateSalesInvoiceItemRequest,
  SalesOrder,
  DeliveryNote
} from '../../core/models/sales.models';
import { Party, Product, Branch } from '../../core/models/master-data.models';

interface InvoiceItemForm {
  productId: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  taxableAmount: number;
  taxAmount: number;
  lineTotal: number;
}

@Component({
  selector: 'app-sales-invoices',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Sales Invoices</h1>
          <p class="page-subtitle">Commercial invoicing, GST split (CGST+SGST / IGST), and ledger receivables</p>
        </div>
        <div class="header-actions">
          <a routerLink="/sales/invoices/new" class="btn btn-primary" id="btn-create-inv">
            <span>+ Create Sales Invoice</span>
          </a>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadInvoices()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Posted (Unpaid)</option>
            <option [ngValue]="3">Partially Paid</option>
            <option [ngValue]="4">Fully Paid</option>
            <option [ngValue]="5">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="customerFilter" (change)="loadInvoices()" id="select-customer-filter">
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
          <p>Loading sales invoices...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table">
          <thead>
            <tr>
              <th>Invoice #</th>
              <th>Date</th>
              <th>Customer</th>
              <th>GST Type</th>
              <th>Taxable</th>
              <th>Tax (GST)</th>
              <th>Total Amount</th>
              <th>Outstanding</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let inv of invoices()">
              <td>
                <span class="font-mono text-bold">{{ inv.invoiceNumber }}</span>
              </td>
              <td>{{ inv.invoiceDate | date:'mediumDate' }}</td>
              <td>{{ inv.customerName || 'N/A' }}</td>
              <td>
                <span class="badge" [ngClass]="inv.isInterState ? 'badge-warning' : 'badge-info'">
                  {{ inv.isInterState ? 'IGST (Inter)' : 'CGST+SGST (Intra)' }}
                </span>
              </td>
              <td>₹{{ inv.subTotal | number:'1.2-2' }}</td>
              <td>₹{{ inv.totalTaxAmount | number:'1.2-2' }}</td>
              <td>
                <strong style="color: var(--primary);">₹{{ inv.totalAmount | number:'1.2-2' }}</strong>
              </td>
              <td>
                <strong [style.color]="inv.outstandingBalance > 0 ? 'var(--danger)' : 'var(--success)'">
                  ₹{{ inv.outstandingBalance | number:'1.2-2' }}
                </strong>
              </td>
              <td>
                <span class="badge" [ngClass]="getStatusClass(inv.status)">
                  {{ inv.statusName }}
                </span>
              </td>
              <td>
                <div class="action-buttons">
                  <button class="btn-icon" (click)="viewDetails(inv)" title="View Details">👁️</button>
                  <button class="btn-icon" (click)="downloadPdf(inv)" title="Download Tax Invoice PDF">📄</button>
                  <button *ngIf="inv.status === 1" class="btn btn-sm btn-success" (click)="postInvoice(inv)" title="Post (Immutable)">
                    Post
                  </button>
                  <button *ngIf="inv.status === 1 || (inv.status === 2 && inv.paidAmount === 0)" class="btn btn-sm btn-danger" (click)="cancelInvoice(inv)" title="Cancel">
                    Cancel
                  </button>
                </div>
              </td>
            </tr>
            <tr *ngIf="invoices().length === 0">
              <td colspan="10" class="empty-state">No sales invoices found.</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Create Invoice Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Create Sales Invoice</h3>
            <button class="close-btn" (click)="closeModal()">×</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newInvoice.branchId" (change)="updateTaxJurisdictionPreview()">
                  <option *ngFor="let b of branches()" [ngValue]="b.id">{{ b.name }} (State: {{ b.stateCode || '27' }})</option>
                </select>
              </div>

              <div class="form-group">
                <label>Customer *</label>
                <select class="form-control" [(ngModel)]="newInvoice.customerId" (change)="onCustomerChanged()">
                  <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }} (POS: {{ c.stateCode || '27' }})</option>
                </select>
              </div>

              <div class="form-group">
                <label>Invoice Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newInvoice.invoiceDate" />
              </div>

              <div class="form-group">
                <label>Due Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newInvoice.dueDate" />
              </div>

              <div class="form-group">
                <label>Link Sales Order (Optional)</label>
                <select class="form-control" [(ngModel)]="newInvoice.salesOrderId">
                  <option [ngValue]="null">-- None --</option>
                  <option *ngFor="let so of customerOrders()" [ngValue]="so.id">{{ so.orderNumber }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Link Delivery Challan (Optional)</label>
                <select class="form-control" [(ngModel)]="newInvoice.deliveryNoteId">
                  <option [ngValue]="null">-- None --</option>
                  <option *ngFor="let dn of customerDeliveries()" [ngValue]="dn.id">{{ dn.deliveryNumber }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Notes</label>
                <input type="text" class="form-control" [(ngModel)]="newInvoice.notes" placeholder="Invoice remarks..." />
              </div>
            </div>

            <!-- Tax Jurisdiction Banner -->
            <div class="alert" [ngClass]="isInterStatePreview ? 'alert-warning' : 'alert-info'" style="margin-top: 10px;">
              <strong>Tax Jurisdiction: </strong>
              <span>
                {{ isInterStatePreview ? 'INTER-STATE SUPPLY ➔ IGST will apply' : 'INTRA-STATE SUPPLY ➔ CGST (50%) + SGST (50%) will apply' }}
              </span>
            </div>

            <!-- Line items -->
            <div class="line-items-section" style="margin-top: 24px;">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px;">
                <h4 style="margin: 0;">Invoice Items</h4>
                <button class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Item</button>
              </div>

              <table class="data-table compact-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 100px;">Qty *</th>
                    <th style="width: 70px;">Unit</th>
                    <th style="width: 110px;">Price (₹)</th>
                    <th style="width: 80px;">Disc %</th>
                    <th style="width: 80px;">GST %</th>
                    <th style="width: 120px;">Taxable</th>
                    <th style="width: 120px;">Line Total</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of invoiceItems; let i = index">
                    <td>
                      <select class="form-control" [(ngModel)]="item.productId" (change)="onProductSelected(item)">
                        <option *ngFor="let p of products()" [ngValue]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.quantity" (input)="recalculateLine(item)" min="0.01" step="0.01" />
                    </td>
                    <td>
                      <input type="text" class="form-control" [(ngModel)]="item.unitCode" readonly />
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
                    <td>₹{{ item.taxableAmount | number:'1.2-2' }}</td>
                    <td>
                      <strong style="color: var(--secondary);">₹{{ item.lineTotal | number:'1.2-2' }}</strong>
                    </td>
                    <td>
                      <button class="btn-icon text-danger" (click)="removeLineItem(i)" [disabled]="invoiceItems.length === 1">×</button>
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Totals summary -->
              <div class="totals-summary" style="margin-top: 16px; display: flex; justify-content: flex-end;">
                <div class="glass-panel" style="padding: 12px 24px; min-width: 280px; text-align: right;">
                  <div>Taxable Subtotal: <strong>₹{{ invSubTotal | number:'1.2-2' }}</strong></div>
                  <div>GST Tax Total: <strong>₹{{ invTaxTotal | number:'1.2-2' }}</strong></div>
                  <div style="font-size: 18px; margin-top: 8px; border-top: 1px solid var(--border-color); padding-top: 8px;">
                    Invoice Grand Total: <strong style="color: var(--primary);">₹{{ invGrandTotal | number:'1.2-2' }}</strong>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-ghost" (click)="closeModal()" [disabled]="isSaving">Cancel</button>
            <button class="btn btn-primary" (click)="saveInvoice()" [disabled]="isSaving" id="btn-save-inv">
              {{ isSaving ? 'Saving...' : 'Create Sales Invoice' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedInvoice" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Invoice Details - {{ selectedInvoice.invoiceNumber }}</h3>
            <button class="close-btn" (click)="selectedInvoice = null">×</button>
          </div>

          <div class="modal-body">
            <div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; margin-bottom: 20px;">
              <div><strong>Customer:</strong> {{ selectedInvoice.customerName }}</div>
              <div><strong>Branch:</strong> {{ selectedInvoice.branchName }}</div>
              <div><strong>Date / Due:</strong> {{ selectedInvoice.invoiceDate | date:'mediumDate' }} / {{ selectedInvoice.dueDate | date:'mediumDate' }}</div>
              <div><strong>Status:</strong> <span class="badge" [ngClass]="getStatusClass(selectedInvoice.status)">{{ selectedInvoice.statusName }}</span></div>
              <div><strong>Place of Supply:</strong> {{ selectedInvoice.placeOfSupplyStateCode }}</div>
              <div><strong>GST Type:</strong> {{ selectedInvoice.isInterState ? 'Inter-State (IGST)' : 'Intra-State (CGST + SGST)' }}</div>
              <div><strong>Paid:</strong> <span style="color: var(--success);">₹{{ selectedInvoice.paidAmount | number:'1.2-2' }}</span></div>
              <div><strong>Balance:</strong> <span style="color: var(--danger);">₹{{ selectedInvoice.outstandingBalance | number:'1.2-2' }}</span></div>
            </div>

            <h4>Invoice Line Items & GST Split</h4>
            <table class="data-table compact-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Quantity</th>
                  <th>Price</th>
                  <th>Taxable</th>
                  <th *ngIf="!selectedInvoice.isInterState">CGST</th>
                  <th *ngIf="!selectedInvoice.isInterState">SGST</th>
                  <th *ngIf="selectedInvoice.isInterState">IGST</th>
                  <th>Total</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedInvoice.items">
                  <td>{{ item.productName }} ({{ item.productCode }})</td>
                  <td>{{ item.quantity | number:'1.2-2' }} {{ item.unitCode }}</td>
                  <td>₹{{ item.unitPrice | number:'1.2-2' }}</td>
                  <td>₹{{ item.taxableAmount | number:'1.2-2' }}</td>
                  <td *ngIf="!selectedInvoice.isInterState">₹{{ item.cgstAmount | number:'1.2-2' }} ({{ item.cgstRate }}%)</td>
                  <td *ngIf="!selectedInvoice.isInterState">₹{{ item.sgstAmount | number:'1.2-2' }} ({{ item.sgstRate }}%)</td>
                  <td *ngIf="selectedInvoice.isInterState">₹{{ item.igstAmount | number:'1.2-2' }} ({{ item.igstRate }}%)</td>
                  <td><strong>₹{{ item.lineTotal | number:'1.2-2' }}</strong></td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button class="btn btn-primary" (click)="downloadPdf(selectedInvoice!)">📄 Download Tax Invoice PDF</button>
            <button class="btn btn-secondary" (click)="selectedInvoice = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class InvoicesComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly documentsService = inject(DocumentsService);

  readonly invoices = signal<SalesInvoice[]>([]);
  readonly customers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly products = signal<Product[]>([]);
  readonly customerOrders = signal<SalesOrder[]>([]);
  readonly customerDeliveries = signal<DeliveryNote[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  statusFilter: SalesInvoiceStatus | null = null;
  customerFilter: string | null = null;

  isModalOpen = signal(false);
  isSaving = false;
  selectedInvoice: SalesInvoice | null = null;
  isInterStatePreview = false;

  newInvoice: any = {
    branchId: '',
    customerId: '',
    invoiceDate: new Date().toISOString().substring(0, 10),
    dueDate: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().substring(0, 10),
    salesOrderId: null,
    deliveryNoteId: null,
    currency: 'INR',
    notes: ''
  };

  invoiceItems: InvoiceItemForm[] = [];
  invSubTotal = 0;
  invTaxTotal = 0;
  invGrandTotal = 0;

  ngOnInit(): void {
    this.loadDropdowns();
    this.loadInvoices();
  }

  loadInvoices(): void {
    this.isLoading.set(true);
    this.salesService.getInvoices(this.customerFilter || undefined, this.statusFilter || undefined).subscribe({
      next: res => {
        this.invoices.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load sales invoices');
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

  onCustomerChanged(): void {
    this.updateTaxJurisdictionPreview();
    if (!this.newInvoice.customerId) {
      this.customerOrders.set([]);
      this.customerDeliveries.set([]);
      return;
    }
    this.salesService.getOrders(this.newInvoice.customerId).subscribe(res => {
      this.customerOrders.set(res.data || []);
    });
    this.salesService.getDeliveries(this.newInvoice.customerId).subscribe(res => {
      this.customerDeliveries.set(res.data || []);
    });
  }

  updateTaxJurisdictionPreview(): void {
    const branch = this.branches().find(b => b.id === this.newInvoice.branchId);
    const customer = this.customers().find(c => c.id === this.newInvoice.customerId);
    const bState = branch?.stateCode || '27';
    const cState = customer?.stateCode || bState;
    this.isInterStatePreview = bState.toUpperCase() !== cState.toUpperCase();
  }

  openCreateModal(): void {
    const bId = this.branches().length > 0 ? this.branches()[0].id : '';
    const cId = this.customers().length > 0 ? this.customers()[0].id : '';
    this.newInvoice = {
      branchId: bId,
      customerId: cId,
      invoiceDate: new Date().toISOString().substring(0, 10),
      dueDate: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().substring(0, 10),
      salesOrderId: null,
      deliveryNoteId: null,
      currency: 'INR',
      notes: ''
    };
    this.onCustomerChanged();
    this.invoiceItems = [];
    this.addLineItem();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    const item: InvoiceItemForm = {
      productId: firstProd?.id || '',
      quantity: 100,
      unitCode: firstProd?.baseUnitCode || 'KG',
      secondaryQuantity: firstProd?.conversionFactor ? Math.round(100 / firstProd.conversionFactor) : undefined,
      secondaryUnitCode: firstProd?.secondaryUnitCode,
      unitPrice: firstProd?.sellingPrice || 150,
      discountPercent: 0,
      taxPercent: firstProd?.gstRatePercent || 18,
      taxableAmount: 0,
      taxAmount: 0,
      lineTotal: 0
    };
    this.recalculateLine(item);
    this.invoiceItems.push(item);
    this.recalculateAll();
  }

  removeLineItem(index: number): void {
    this.invoiceItems.splice(index, 1);
    this.recalculateAll();
  }

  onProductSelected(item: InvoiceItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    if (prod) {
      item.unitCode = prod.baseUnitCode;
      item.unitPrice = prod.sellingPrice;
      item.taxPercent = prod.gstRatePercent;
      item.secondaryUnitCode = prod.secondaryUnitCode;
      if (prod.conversionFactor && item.quantity) {
        item.secondaryQuantity = Math.round(item.quantity / prod.conversionFactor);
      }
      this.recalculateLine(item);
      this.recalculateAll();
    }
  }

  recalculateLine(item: InvoiceItemForm): void {
    const gross = (item.quantity || 0) * (item.unitPrice || 0);
    const disc = gross * ((item.discountPercent || 0) / 100);
    item.taxableAmount = gross - disc;
    item.taxAmount = item.taxableAmount * ((item.taxPercent || 0) / 100);
    item.lineTotal = item.taxableAmount + item.taxAmount;
    this.recalculateAll();
  }

  recalculateAll(): void {
    let sub = 0;
    let tax = 0;
    for (const item of this.invoiceItems) {
      sub += item.taxableAmount || 0;
      tax += item.taxAmount || 0;
    }
    this.invSubTotal = sub;
    this.invTaxTotal = tax;
    this.invGrandTotal = sub + tax;
  }

  saveInvoice(): void {
    if (!this.newInvoice.branchId || !this.newInvoice.customerId || this.invoiceItems.length === 0) {
      this.errorMessage.set('Please select branch, customer, and add line items.');
      return;
    }

    this.isSaving = true;
    const req: CreateSalesInvoiceRequest = {
      branchId: this.newInvoice.branchId,
      customerId: this.newInvoice.customerId,
      invoiceDate: new Date(this.newInvoice.invoiceDate).toISOString(),
      dueDate: new Date(this.newInvoice.dueDate).toISOString(),
      salesOrderId: this.newInvoice.salesOrderId || undefined,
      deliveryNoteId: this.newInvoice.deliveryNoteId || undefined,
      currency: this.newInvoice.currency,
      notes: this.newInvoice.notes,
      items: this.invoiceItems.map(i => ({
        productId: i.productId,
        quantity: i.quantity,
        unitCode: i.unitCode,
        unitPrice: i.unitPrice,
        discountPercent: i.discountPercent,
        taxPercent: i.taxPercent,
        secondaryQuantity: i.secondaryQuantity,
        secondaryUnitCode: i.secondaryUnitCode
      }))
    };

    this.salesService.createInvoice(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Sales invoice draft created.');
        this.loadInvoices();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save sales invoice');
      }
    });
  }

  postInvoice(inv: SalesInvoice): void {
    if (!confirm(`Post invoice ${inv.invoiceNumber}? Once posted, it becomes immutable according to compliance rules.`)) {
      return;
    }

    this.salesService.postInvoice(inv.id).subscribe({
      next: () => {
        this.successMessage.set(`Invoice ${inv.invoiceNumber} posted successfully.`);
        this.loadInvoices();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Post failed')
    });
  }

  cancelInvoice(inv: SalesInvoice): void {
    const reason = prompt(`Enter cancellation reason for invoice ${inv.invoiceNumber}:`);
    if (!reason) return;

    this.salesService.cancelInvoice(inv.id, reason).subscribe({
      next: () => {
        this.successMessage.set(`Invoice ${inv.invoiceNumber} cancelled.`);
        this.loadInvoices();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Cancel failed')
    });
  }

  viewDetails(inv: SalesInvoice): void {
    this.selectedInvoice = inv;
  }

  downloadPdf(inv: SalesInvoice): void {
    this.documentsService.downloadInvoicePdf(inv.id, inv.invoiceNumber).subscribe({
      next: blob => {
        this.documentsService.triggerDownload(blob, `Invoice_${inv.invoiceNumber}.pdf`);
      },
      error: () => {
        this.errorMessage.set('Failed to download invoice PDF.');
      }
    });
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-submitted'; // Posted
      case 3: return 'status-partially'; // PartiallyPaid
      case 4: return 'status-approved'; // Paid
      case 5: return 'status-cancelled'; // Cancelled
      default: return 'status-draft';
    }
  }
}
