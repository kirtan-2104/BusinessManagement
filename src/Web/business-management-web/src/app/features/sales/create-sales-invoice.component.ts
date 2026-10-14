import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ToastService } from '../../core/services/toast.service';
import {
  CreateSalesInvoiceRequest,
  CreateSalesInvoiceItemRequest,
  SalesOrder,
  DeliveryNote
} from '../../core/models/sales.models';
import { Party, Product, Branch, PartyType } from '../../core/models/master-data.models';

interface InvoiceLineItemDraft {
  productId: string;
  productName: string;
  productCode: string;
  hsnCode: string;
  quantity: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  taxAmount: number;
  lineTotal: number;
}

@Component({
  selector: 'app-create-sales-invoice',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container">
      <!-- Breadcrumb & Top Bar -->
      <div class="page-header">
        <div class="header-left">
          <a routerLink="/sales/invoices" class="btn btn-secondary btn-sm back-link" id="link-back-invoices">
            <span>← Back to Invoices</span>
          </a>
          <div>
            <h1 class="page-title">Create Sales Invoice</h1>
            <p class="page-subtitle">Commercial B2B/B2C tax invoice with real-time GST computation and receivables booking</p>
          </div>
        </div>
        <div class="header-actions">
          <button
            type="button"
            class="btn btn-secondary"
            [disabled]="isSubmitting()"
            (click)="saveInvoice(false)"
            id="btn-save-draft"
          >
            Save Draft
          </button>
          <button
            type="button"
            class="btn btn-primary"
            [disabled]="isSubmitting() || !isFormValid()"
            (click)="saveInvoice(true)"
            id="btn-save-post"
          >
            {{ isSubmitting() ? 'Processing...' : 'Save & Post Invoice' }}
          </button>
        </div>
      </div>

      <!-- Main Form Grid -->
      <div class="invoice-form-grid">
        <!-- Header Parameters Card -->
        <div class="card glass-panel form-card">
          <h3 class="card-section-title">1. Invoice Header & Customer</h3>
          
          <div class="form-row-3">
            <div class="form-group">
              <label for="inv-branch">Branch *</label>
              <select
                id="inv-branch"
                class="form-control"
                [(ngModel)]="selectedBranchId"
                (change)="onBranchChange()"
              >
                <option value="" disabled>Select Operating Branch</option>
                @for (b of branches(); track b.id) {
                  <option [value]="b.id">{{ b.name }} ({{ b.code }}) - State: {{ b.stateCode || 'N/A' }}</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="inv-customer">Customer (Debtor) *</label>
              <select
                id="inv-customer"
                class="form-control"
                [(ngModel)]="selectedCustomerId"
                (change)="onCustomerChange()"
              >
                <option value="" disabled>Select Customer</option>
                @for (c of customers(); track c.id) {
                  <option [value]="c.id">{{ c.name }} ({{ c.code }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="inv-pos">Place of Supply (State Code) *</label>
              <input
                id="inv-pos"
                type="text"
                class="form-control"
                [(ngModel)]="placeOfSupplyStateCode"
                placeholder="e.g. 27, 29, 07"
                (input)="recalculateAll()"
              />
            </div>
          </div>

          <div class="form-row-3" style="margin-top: 14px;">
            <div class="form-group">
              <label for="inv-date">Invoice Date *</label>
              <input
                id="inv-date"
                type="date"
                class="form-control"
                [(ngModel)]="invoiceDate"
              />
            </div>

            <div class="form-group">
              <label for="inv-duedate">Payment Due Date *</label>
              <input
                id="inv-duedate"
                type="date"
                class="form-control"
                [(ngModel)]="dueDate"
              />
            </div>

            <div class="form-group">
              <label for="inv-currency">Currency</label>
              <input
                id="inv-currency"
                type="text"
                class="form-control"
                [(ngModel)]="currency"
                readonly
              />
            </div>
          </div>

          <!-- Customer Meta Box (if selected) -->
          @if (selectedCustomer(); as cust) {
            <div class="customer-info-box">
              <div class="info-pill">
                <span class="info-label">GSTIN:</span>
                <span class="info-val">{{ cust.gstNumber || 'Unregistered' }}</span>
              </div>
              <div class="info-pill">
                <span class="info-label">State:</span>
                <span class="info-val">{{ cust.state || 'N/A' }} (Code: {{ cust.stateCode || 'N/A' }})</span>
              </div>
              <div class="info-pill">
                <span class="info-label">Credit Limit:</span>
                <span class="info-val">₹{{ cust.creditLimit | number:'1.2-2' }}</span>
              </div>
              <div class="info-pill">
                <span class="info-label">Credit Terms:</span>
                <span class="info-val">{{ cust.creditDays }} Days</span>
              </div>
            </div>
          }

          <!-- Optional References -->
          <div class="form-row-3" style="margin-top: 14px;">
            <div class="form-group">
              <label for="inv-so">Linked Sales Order (Optional)</label>
              <select
                id="inv-so"
                class="form-control"
                [(ngModel)]="selectedSalesOrderId"
              >
                <option [ngValue]="null">-- None --</option>
                @for (so of customerSalesOrders(); track so.id) {
                  <option [ngValue]="so.id">{{ so.orderNumber }} ({{ so.orderDate | date:'shortDate' }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="inv-dn">Linked Dispatch Challan (Optional)</label>
              <select
                id="inv-dn"
                class="form-control"
                [(ngModel)]="selectedDeliveryNoteId"
              >
                <option [ngValue]="null">-- None --</option>
                @for (dn of customerDeliveries(); track dn.id) {
                  <option [ngValue]="dn.id">{{ dn.deliveryNumber }} ({{ dn.deliveryDate | date:'shortDate' }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="inv-notes">Notes / Remarks</label>
              <input
                id="inv-notes"
                type="text"
                class="form-control"
                [(ngModel)]="notes"
                placeholder="Payment instructions, PO reference..."
              />
            </div>
          </div>

          <!-- Tax Jurisdiction Banner -->
          <div class="tax-jurisdiction-banner" [class.inter-state]="isInterState()">
            <span class="banner-icon">{{ isInterState() ? '🌐' : '📍' }}</span>
            <div class="banner-content">
              <strong>{{ isInterState() ? 'INTER-STATE SUPPLY' : 'INTRA-STATE SUPPLY' }}</strong>
              <span>
                {{ isInterState() ? 'Integrated GST (IGST 100%) applies because customer Place of Supply differs from Branch state.' : 'Central & State GST (CGST 50% + SGST 50%) apply because transaction is within the same state.' }}
              </span>
            </div>
          </div>
        </div>

        <!-- Line Items Card -->
        <div class="card glass-panel form-card">
          <div class="section-header-flex">
            <div>
              <h3 class="card-section-title" style="margin-bottom: 2px;">2. Invoice Line Items</h3>
              <p class="section-desc">Select products, verify HSN code, set quantities and pricing</p>
            </div>
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              (click)="addLineItem()"
              id="btn-add-line-item"
            >
              + Add Item
            </button>
          </div>

          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th style="width: 40px;">#</th>
                  <th style="min-width: 220px;">Product *</th>
                  <th style="width: 90px;">HSN</th>
                  <th style="width: 100px;">Qty *</th>
                  <th style="width: 70px;">Unit</th>
                  <th style="width: 110px;">Price (₹) *</th>
                  <th style="width: 80px;">Disc %</th>
                  <th style="width: 80px;">GST %</th>
                  <th style="width: 120px; text-align: right;">Taxable</th>
                  <th style="width: 110px; text-align: right;">GST Amt</th>
                  <th style="width: 130px; text-align: right;">Line Total</th>
                  <th style="width: 45px;"></th>
                </tr>
              </thead>
              <tbody>
                @for (item of lineItems; track $index; let i = $index) {
                  <tr>
                    <td>{{ i + 1 }}</td>
                    <td>
                      <select
                        class="form-control"
                        [(ngModel)]="item.productId"
                        (change)="onProductSelected(item)"
                      >
                        <option value="" disabled>Select Product</option>
                        @for (p of products(); track p.id) {
                          <option [value]="p.id">{{ p.name }} ({{ p.code }})</option>
                        }
                      </select>
                    </td>
                    <td>
                      <span class="hsn-pill">{{ item.hsnCode || '—' }}</span>
                    </td>
                    <td>
                      <input
                        type="number"
                        class="form-control"
                        [(ngModel)]="item.quantity"
                        (input)="recalculateLine(item)"
                        min="0.01"
                        step="0.01"
                      />
                    </td>
                    <td>
                      <input
                        type="text"
                        class="form-control"
                        [(ngModel)]="item.unitCode"
                        readonly
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        class="form-control"
                        [(ngModel)]="item.unitPrice"
                        (input)="recalculateLine(item)"
                        min="0"
                        step="0.01"
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        class="form-control"
                        [(ngModel)]="item.discountPercent"
                        (input)="recalculateLine(item)"
                        min="0"
                        max="100"
                        step="0.5"
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        class="form-control"
                        [(ngModel)]="item.taxPercent"
                        (input)="recalculateLine(item)"
                        min="0"
                        max="28"
                        step="1"
                      />
                    </td>
                    <td class="num-cell">
                      ₹{{ item.taxableAmount | number:'1.2-2' }}
                    </td>
                    <td class="num-cell">
                      <span class="tax-amt">₹{{ item.taxAmount | number:'1.2-2' }}</span>
                    </td>
                    <td class="num-cell">
                      <strong class="line-total-cell">₹{{ item.lineTotal | number:'1.2-2' }}</strong>
                    </td>
                    <td>
                      <button
                        type="button"
                        class="btn-icon text-danger"
                        (click)="removeLineItem(i)"
                        [disabled]="lineItems.length === 1"
                        title="Remove Item"
                      >
                        ✕
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>

        <!-- Invoice Calculation Summary Card -->
        <div class="summary-wrapper">
          <div class="summary-card glass-panel">
            <h4 class="summary-title">Summary & Tax Breakdown</h4>
            
            <div class="summary-row">
              <span class="summary-label">Taxable Subtotal:</span>
              <span class="summary-val">₹{{ subtotalTaxable() | number:'1.2-2' }}</span>
            </div>

            @if (isInterState()) {
              <div class="summary-row">
                <span class="summary-label">IGST (Integrated Tax):</span>
                <span class="summary-val">₹{{ totalIgst() | number:'1.2-2' }}</span>
              </div>
            } @else {
              <div class="summary-row">
                <span class="summary-label">CGST (Central Tax):</span>
                <span class="summary-val">₹{{ totalCgst() | number:'1.2-2' }}</span>
              </div>
              <div class="summary-row">
                <span class="summary-label">SGST (State Tax):</span>
                <span class="summary-val">₹{{ totalSgst() | number:'1.2-2' }}</span>
              </div>
            }

            <div class="summary-row summary-highlight">
              <span class="summary-label">Total Tax Amount:</span>
              <span class="summary-val">₹{{ totalTax() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-divider"></div>

            <div class="summary-row grand-total-row">
              <span class="summary-label">Grand Total (INR):</span>
              <span class="summary-val grand-total-val">₹{{ grandTotal() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-actions">
              <button
                type="button"
                class="btn btn-secondary w-full"
                [disabled]="isSubmitting()"
                (click)="saveInvoice(false)"
              >
                Save as Draft
              </button>
              <button
                type="button"
                class="btn btn-primary w-full"
                [disabled]="isSubmitting() || !isFormValid()"
                (click)="saveInvoice(true)"
              >
                {{ isSubmitting() ? 'Posting...' : 'Save & Post Invoice' }}
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 20px;
      max-width: 1400px;
      margin: 0 auto;
    }

    .header-left {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .back-link {
      width: fit-content;
      margin-bottom: 4px;
      text-decoration: none;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 16px;
      flex-wrap: wrap;
    }

    .header-actions {
      display: flex;
      gap: 12px;
      align-items: center;
    }

    .invoice-form-grid {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .form-card {
      padding: 24px;
      border-radius: var(--radius-lg, 12px);
    }

    .card-section-title {
      font-size: 1.125rem;
      font-weight: 700;
      color: var(--text-main);
      margin-bottom: 16px;
    }

    .section-desc {
      font-size: 0.8125rem;
      color: var(--text-muted);
      margin: 0;
    }

    .section-header-flex {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 16px;
    }

    .form-row-3 {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
      gap: 16px;
    }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .form-group label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--text-muted);
    }

    .customer-info-box {
      margin-top: 14px;
      padding: 12px 16px;
      border-radius: var(--radius-md, 8px);
      background: rgba(99, 102, 241, 0.06);
      border: 1px solid rgba(99, 102, 241, 0.2);
      display: flex;
      flex-wrap: wrap;
      gap: 16px;
    }

    .info-pill {
      display: flex;
      align-items: center;
      gap: 6px;
      font-size: 0.8125rem;
    }

    .info-label {
      color: var(--text-dim);
      font-weight: 600;
    }

    .info-val {
      color: var(--text-main);
      font-weight: 700;
    }

    .tax-jurisdiction-banner {
      margin-top: 16px;
      padding: 12px 16px;
      border-radius: var(--radius-md, 8px);
      display: flex;
      align-items: center;
      gap: 12px;
      background: rgba(14, 165, 233, 0.08);
      border: 1px solid rgba(14, 165, 233, 0.3);
      color: #38bdf8;
      font-size: 0.8125rem;
    }

    .tax-jurisdiction-banner.inter-state {
      background: rgba(245, 158, 11, 0.08);
      border-color: rgba(245, 158, 11, 0.3);
      color: #fbbf24;
    }

    .banner-icon {
      font-size: 1.25rem;
    }

    .banner-content {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .table-responsive {
      overflow-x: auto;
    }

    .hsn-pill {
      font-family: monospace;
      font-size: 0.75rem;
      padding: 2px 6px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.06);
      color: var(--text-muted);
    }

    .num-cell {
      text-align: right;
      font-family: monospace;
      font-size: 0.875rem;
    }

    .tax-amt {
      color: #a5b4fc;
    }

    .line-total-cell {
      color: #34d399;
    }

    .btn-icon {
      background: transparent;
      border: none;
      cursor: pointer;
      font-size: 1rem;
      padding: 4px;
      line-height: 1;
    }

    .btn-icon:disabled {
      opacity: 0.3;
      cursor: not-allowed;
    }

    .summary-wrapper {
      display: flex;
      justify-content: flex-end;
    }

    .summary-card {
      width: 100%;
      max-width: 440px;
      padding: 20px;
      border-radius: var(--radius-lg, 12px);
      display: flex;
      flex-direction: column;
      gap: 12px;
    }

    .summary-title {
      font-size: 1rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0 0 8px 0;
      padding-bottom: 8px;
      border-bottom: 1px solid var(--border-color);
    }

    .summary-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 0.875rem;
    }

    .summary-label {
      color: var(--text-muted);
    }

    .summary-val {
      font-family: monospace;
      font-weight: 600;
      color: var(--text-main);
    }

    .summary-highlight {
      color: #a5b4fc;
    }

    .summary-divider {
      height: 1px;
      background: var(--border-color);
      margin: 4px 0;
    }

    .grand-total-row {
      font-size: 1.125rem;
      font-weight: 700;
    }

    .grand-total-val {
      color: #10b981;
      font-size: 1.25rem;
    }

    .summary-actions {
      display: flex;
      flex-direction: column;
      gap: 10px;
      margin-top: 12px;
    }

    .w-full {
      width: 100%;
    }
  `]
})
export class CreateSalesInvoiceComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly toastService = inject(ToastService);
  private readonly router = inject(Router);

  // Lookups
  readonly branches = signal<Branch[]>([]);
  readonly customers = signal<Party[]>([]);
  readonly products = signal<Product[]>([]);
  readonly customerSalesOrders = signal<SalesOrder[]>([]);
  readonly customerDeliveries = signal<DeliveryNote[]>([]);

  // State
  selectedBranchId: string = '';
  selectedCustomerId: string = '';
  selectedSalesOrderId: string | null = null;
  selectedDeliveryNoteId: string | null = null;
  invoiceDate: string = new Date().toISOString().split('T')[0];
  dueDate: string = new Date(Date.now() + 30 * 86400000).toISOString().split('T')[0];
  currency: string = 'INR';
  placeOfSupplyStateCode: string = '';
  notes: string = '';

  isSubmitting = signal<boolean>(false);

  lineItems: InvoiceLineItemDraft[] = [
    {
      productId: '',
      productName: '',
      productCode: '',
      hsnCode: '',
      quantity: 1,
      unitCode: 'PCS',
      unitPrice: 0,
      discountPercent: 0,
      taxPercent: 18,
      taxableAmount: 0,
      cgstAmount: 0,
      sgstAmount: 0,
      igstAmount: 0,
      taxAmount: 0,
      lineTotal: 0
    }
  ];

  readonly selectedBranch = computed(() => {
    return this.branches().find(b => b.id === this.selectedBranchId);
  });

  readonly selectedCustomer = computed(() => {
    return this.customers().find(c => c.id === this.selectedCustomerId);
  });

  readonly isInterState = computed(() => {
    const branch = this.selectedBranch();
    const branchState = branch?.stateCode?.trim() || '';
    const pos = this.placeOfSupplyStateCode.trim();
    if (!branchState || !pos) return false;
    return branchState.toLowerCase() !== pos.toLowerCase();
  });

  readonly subtotalTaxable = computed(() => {
    return this.lineItems.reduce((acc, it) => acc + (it.taxableAmount || 0), 0);
  });

  readonly totalCgst = computed(() => {
    return this.lineItems.reduce((acc, it) => acc + (it.cgstAmount || 0), 0);
  });

  readonly totalSgst = computed(() => {
    return this.lineItems.reduce((acc, it) => acc + (it.sgstAmount || 0), 0);
  });

  readonly totalIgst = computed(() => {
    return this.lineItems.reduce((acc, it) => acc + (it.igstAmount || 0), 0);
  });

  readonly totalTax = computed(() => {
    return this.totalCgst() + this.totalSgst() + this.totalIgst();
  });

  readonly grandTotal = computed(() => {
    return this.subtotalTaxable() + this.totalTax();
  });

  ngOnInit(): void {
    this.loadBranches();
    this.loadCustomers();
    this.loadProducts();
  }

  loadBranches(): void {
    this.masterDataService.getBranches(true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.branches.set(res.data);
          if (res.data.length > 0) {
            this.selectedBranchId = res.data[0].id;
          }
        }
      }
    });
  }

  loadCustomers(): void {
    this.masterDataService.getParties(undefined, PartyType.Customer, undefined, true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.customers.set(res.data);
        }
      }
    });
  }

  loadProducts(): void {
    this.masterDataService.getProducts(undefined, undefined, undefined, true, 1, 100).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.products.set(res.data);
        }
      }
    });
  }

  onBranchChange(): void {
    this.recalculateAll();
  }

  onCustomerChange(): void {
    const cust = this.selectedCustomer();
    if (cust) {
      if (cust.stateCode) {
        this.placeOfSupplyStateCode = cust.stateCode;
      }
      if (cust.creditDays) {
        const d = new Date(this.invoiceDate);
        d.setDate(d.getDate() + cust.creditDays);
        this.dueDate = d.toISOString().split('T')[0];
      }
      this.loadCustomerOrdersAndDeliveries(cust.id);
    }
    this.recalculateAll();
  }

  loadCustomerOrdersAndDeliveries(customerId: string): void {
    this.salesService.getOrders(customerId).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.customerSalesOrders.set(res.data);
        }
      }
    });

    this.salesService.getDeliveries(customerId).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.customerDeliveries.set(res.data);
        }
      }
    });
  }

  onProductSelected(item: InvoiceLineItemDraft): void {
    const p = this.products().find(prod => prod.id === item.productId);
    if (p) {
      item.productName = p.name;
      item.productCode = p.code;
      item.unitCode = p.baseUnitCode || 'PCS';
      item.unitPrice = p.sellingPrice || 0;
      item.hsnCode = p.hsnCode || '';
      item.taxPercent = p.gstRatePercent ?? 18;
    }
    this.recalculateLine(item);
  }

  recalculateLine(item: InvoiceLineItemDraft): void {
    const qty = Number(item.quantity) || 0;
    const price = Number(item.unitPrice) || 0;
    const disc = Number(item.discountPercent) || 0;
    const taxRate = Number(item.taxPercent) || 0;

    const gross = qty * price;
    const discountAmt = (gross * disc) / 100;
    const taxable = Math.max(0, gross - discountAmt);
    item.taxableAmount = Math.round(taxable * 100) / 100;

    const isInter = this.isInterState();
    if (isInter) {
      item.cgstAmount = 0;
      item.sgstAmount = 0;
      item.igstAmount = Math.round(((item.taxableAmount * taxRate) / 100) * 100) / 100;
      item.taxAmount = item.igstAmount;
    } else {
      const halfRate = taxRate / 2;
      item.cgstAmount = Math.round(((item.taxableAmount * halfRate) / 100) * 100) / 100;
      item.sgstAmount = Math.round(((item.taxableAmount * halfRate) / 100) * 100) / 100;
      item.igstAmount = 0;
      item.taxAmount = item.cgstAmount + item.sgstAmount;
    }

    item.lineTotal = Math.round((item.taxableAmount + item.taxAmount) * 100) / 100;
  }

  recalculateAll(): void {
    for (const item of this.lineItems) {
      this.recalculateLine(item);
    }
  }

  addLineItem(): void {
    this.lineItems.push({
      productId: '',
      productName: '',
      productCode: '',
      hsnCode: '',
      quantity: 1,
      unitCode: 'PCS',
      unitPrice: 0,
      discountPercent: 0,
      taxPercent: 18,
      taxableAmount: 0,
      cgstAmount: 0,
      sgstAmount: 0,
      igstAmount: 0,
      taxAmount: 0,
      lineTotal: 0
    });
  }

  removeLineItem(index: number): void {
    if (this.lineItems.length > 1) {
      this.lineItems.splice(index, 1);
    }
  }

  isFormValid(): boolean {
    if (!this.selectedBranchId || !this.selectedCustomerId || !this.placeOfSupplyStateCode) {
      return false;
    }
    if (this.lineItems.length === 0) return false;
    for (const item of this.lineItems) {
      if (!item.productId || item.quantity <= 0 || item.unitPrice < 0) {
        return false;
      }
    }
    return true;
  }

  saveInvoice(postImmediately: boolean): void {
    if (!this.isFormValid()) {
      this.toastService.showWarning('Please fill all required invoice fields and valid line items.');
      return;
    }

    this.isSubmitting.set(true);

    const items: CreateSalesInvoiceItemRequest[] = this.lineItems.map(it => ({
      productId: it.productId,
      quantity: it.quantity,
      unitCode: it.unitCode,
      unitPrice: it.unitPrice,
      discountPercent: it.discountPercent,
      taxPercent: it.taxPercent
    }));

    const req: CreateSalesInvoiceRequest = {
      branchId: this.selectedBranchId,
      customerId: this.selectedCustomerId,
      invoiceDate: this.invoiceDate,
      dueDate: this.dueDate,
      salesOrderId: this.selectedSalesOrderId || undefined,
      deliveryNoteId: this.selectedDeliveryNoteId || undefined,
      currency: this.currency,
      notes: this.notes || undefined,
      items
    };

    this.salesService.createInvoice(req).subscribe({
      next: res => {
        if (res.success && res.data) {
          const invId = res.data.id;
          const invNum = res.data.invoiceNumber;

          if (postImmediately) {
            this.salesService.postInvoice(invId).subscribe({
              next: postRes => {
                this.isSubmitting.set(false);
                this.toastService.showSuccess(`Invoice ${invNum} created and posted to general ledger successfully!`);
                this.router.navigate(['/sales/invoices']);
              },
              error: () => {
                this.isSubmitting.set(false);
                // Even if posting fails, invoice was drafted
                this.toastService.showWarning(`Invoice ${invNum} saved as Draft, but automatic posting failed.`);
                this.router.navigate(['/sales/invoices']);
              }
            });
          } else {
            this.isSubmitting.set(false);
            this.toastService.showSuccess(`Draft Invoice ${invNum} saved successfully.`);
            this.router.navigate(['/sales/invoices']);
          }
        } else {
          this.isSubmitting.set(false);
        }
      },
      error: () => {
        this.isSubmitting.set(false);
      }
    });
  }
}
