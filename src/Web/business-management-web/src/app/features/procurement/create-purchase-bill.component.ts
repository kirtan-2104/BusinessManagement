import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ProcurementService } from '../../core/services/procurement.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ToastService } from '../../core/services/toast.service';
import {
  CreatePurchaseBillRequest,
  CreatePurchaseBillItemRequest,
  PurchaseOrder,
  GoodsReceipt
} from '../../core/models/procurement.models';
import { Party, Product, Branch, PartyType } from '../../core/models/master-data.models';

interface PurchaseBillLineDraft {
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
  taxAmount: number;
  lineTotal: number;
}

@Component({
  selector: 'app-create-purchase-bill',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container">
      <!-- Breadcrumb & Top Bar -->
      <div class="page-header">
        <div class="header-left">
          <a routerLink="/procurement/bills" class="btn btn-secondary btn-sm back-link" id="link-back-bills">
            <span>← Back to Bills</span>
          </a>
          <div>
            <h1 class="page-title">New Vendor Bill</h1>
            <p class="page-subtitle">Enter supplier invoice, match GRN receipts, and record payables in general ledger</p>
          </div>
        </div>
        <div class="header-actions">
          <button
            type="button"
            class="btn btn-secondary"
            [disabled]="isSubmitting()"
            (click)="saveBill(false)"
            id="btn-save-draft-bill"
          >
            Save Draft
          </button>
          <button
            type="button"
            class="btn btn-primary"
            [disabled]="isSubmitting() || !isFormValid()"
            (click)="saveBill(true)"
            id="btn-save-post-bill"
          >
            {{ isSubmitting() ? 'Processing...' : 'Save & Post Bill' }}
          </button>
        </div>
      </div>

      <!-- Main Form Grid -->
      <div class="bill-form-grid">
        <!-- Bill Header Card -->
        <div class="card glass-panel form-card">
          <h3 class="card-section-title">1. Bill Header & Supplier Details</h3>

          <div class="form-row-3">
            <div class="form-group">
              <label for="bill-branch">Branch *</label>
              <select
                id="bill-branch"
                class="form-control"
                [(ngModel)]="selectedBranchId"
              >
                <option value="" disabled>Select Branch</option>
                @for (b of branches(); track b.id) {
                  <option [value]="b.id">{{ b.name }} ({{ b.code }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="bill-supplier">Supplier / Vendor *</label>
              <select
                id="bill-supplier"
                class="form-control"
                [(ngModel)]="selectedSupplierId"
                (change)="onSupplierChange()"
              >
                <option value="" disabled>Select Supplier</option>
                @for (s of suppliers(); track s.id) {
                  <option [value]="s.id">{{ s.name }} ({{ s.code }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="bill-supp-inv">Supplier Invoice No. *</label>
              <input
                id="bill-supp-inv"
                type="text"
                class="form-control"
                [(ngModel)]="supplierInvoiceNumber"
                placeholder="e.g. INV-2026-9041"
              />
            </div>
          </div>

          <div class="form-row-3" style="margin-top: 14px;">
            <div class="form-group">
              <label for="bill-date">Bill Date *</label>
              <input
                id="bill-date"
                type="date"
                class="form-control"
                [(ngModel)]="billDate"
              />
            </div>

            <div class="form-group">
              <label for="bill-duedate">Payment Due Date *</label>
              <input
                id="bill-duedate"
                type="date"
                class="form-control"
                [(ngModel)]="dueDate"
              />
            </div>

            <div class="form-group">
              <label for="bill-currency">Currency</label>
              <input
                id="bill-currency"
                type="text"
                class="form-control"
                [(ngModel)]="currency"
                readonly
              />
            </div>
          </div>

          <!-- Supplier Meta Details -->
          @if (selectedSupplier(); as sup) {
            <div class="supplier-info-box">
              <div class="info-pill">
                <span class="info-label">GSTIN:</span>
                <span class="info-val">{{ sup.gstNumber || 'Unregistered' }}</span>
              </div>
              <div class="info-pill">
                <span class="info-label">State:</span>
                <span class="info-val">{{ sup.state || 'N/A' }} (Code: {{ sup.stateCode || 'N/A' }})</span>
              </div>
              <div class="info-pill">
                <span class="info-label">Payment Terms:</span>
                <span class="info-val">{{ sup.creditDays }} Days</span>
              </div>
              <div class="info-pill">
                <span class="info-label">PAN:</span>
                <span class="info-val">{{ sup.panNumber || 'N/A' }}</span>
              </div>
            </div>
          }

          <!-- Optional GRN and PO references -->
          <div class="form-row-3" style="margin-top: 14px;">
            <div class="form-group">
              <label for="bill-po">Purchase Order (Optional)</label>
              <select
                id="bill-po"
                class="form-control"
                [(ngModel)]="selectedPurchaseOrderId"
              >
                <option [ngValue]="null">-- None --</option>
                @for (po of supplierPurchaseOrders(); track po.id) {
                  <option [ngValue]="po.id">{{ po.orderNumber }} ({{ po.orderDate | date:'shortDate' }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="bill-grn">Goods Receipt Note (GRN) (Optional)</label>
              <select
                id="bill-grn"
                class="form-control"
                [(ngModel)]="selectedGoodsReceiptNoteId"
              >
                <option [ngValue]="null">-- None --</option>
                @for (grn of supplierGoodsReceipts(); track grn.id) {
                  <option [ngValue]="grn.id">{{ grn.grnNumber }} ({{ grn.receivedDate | date:'shortDate' }})</option>
                }
              </select>
            </div>

            <div class="form-group">
              <label for="bill-notes">Notes / Remarks</label>
              <input
                id="bill-notes"
                type="text"
                class="form-control"
                [(ngModel)]="notes"
                placeholder="Vendor terms, payment reference..."
              />
            </div>
          </div>
        </div>

        <!-- Line Items Card -->
        <div class="card glass-panel form-card">
          <div class="section-header-flex">
            <div>
              <h3 class="card-section-title" style="margin-bottom: 2px;">2. Billed Items</h3>
              <p class="section-desc">Line items, procurement costs, discounts, and tax components</p>
            </div>
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              (click)="addLineItem()"
              id="btn-add-bill-item"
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
                  <th style="width: 110px;">Cost Price (₹) *</th>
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

        <!-- Summary Card -->
        <div class="summary-wrapper">
          <div class="summary-card glass-panel">
            <h4 class="summary-title">Bill Financial Summary</h4>

            <div class="summary-row">
              <span class="summary-label">Subtotal (Before Tax):</span>
              <span class="summary-val">₹{{ subtotalTaxable() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-row summary-highlight">
              <span class="summary-label">Total Input Tax (GST):</span>
              <span class="summary-val">₹{{ totalTax() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-divider"></div>

            <div class="summary-row grand-total-row">
              <span class="summary-label">Total Bill Amount (INR):</span>
              <span class="summary-val grand-total-val">₹{{ grandTotal() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-actions">
              <button
                type="button"
                class="btn btn-secondary w-full"
                [disabled]="isSubmitting()"
                (click)="saveBill(false)"
              >
                Save as Draft
              </button>
              <button
                type="button"
                class="btn btn-primary w-full"
                [disabled]="isSubmitting() || !isFormValid()"
                (click)="saveBill(true)"
              >
                {{ isSubmitting() ? 'Posting...' : 'Save & Post Bill' }}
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

    .bill-form-grid {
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

    .supplier-info-box {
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
      color: #38bdf8;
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
      color: #38bdf8;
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
export class CreatePurchaseBillComponent implements OnInit {
  private readonly procurementService = inject(ProcurementService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly toastService = inject(ToastService);
  private readonly router = inject(Router);

  // Lookups
  readonly branches = signal<Branch[]>([]);
  readonly suppliers = signal<Party[]>([]);
  readonly products = signal<Product[]>([]);
  readonly supplierPurchaseOrders = signal<PurchaseOrder[]>([]);
  readonly supplierGoodsReceipts = signal<GoodsReceipt[]>([]);

  // State
  selectedBranchId: string = '';
  selectedSupplierId: string = '';
  supplierInvoiceNumber: string = '';
  selectedPurchaseOrderId: string | null = null;
  selectedGoodsReceiptNoteId: string | null = null;
  billDate: string = new Date().toISOString().split('T')[0];
  dueDate: string = new Date(Date.now() + 30 * 86400000).toISOString().split('T')[0];
  currency: string = 'INR';
  notes: string = '';

  isSubmitting = signal<boolean>(false);

  lineItems: PurchaseBillLineDraft[] = [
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
      taxAmount: 0,
      lineTotal: 0
    }
  ];

  readonly selectedSupplier = computed(() => {
    return this.suppliers().find(s => s.id === this.selectedSupplierId);
  });

  readonly subtotalTaxable = computed(() => {
    return this.lineItems.reduce((acc, it) => acc + (it.taxableAmount || 0), 0);
  });

  readonly totalTax = computed(() => {
    return this.lineItems.reduce((acc, it) => acc + (it.taxAmount || 0), 0);
  });

  readonly grandTotal = computed(() => {
    return this.subtotalTaxable() + this.totalTax();
  });

  ngOnInit(): void {
    this.loadBranches();
    this.loadSuppliers();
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

  loadSuppliers(): void {
    this.masterDataService.getParties(undefined, PartyType.Supplier, undefined, true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.suppliers.set(res.data);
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

  onSupplierChange(): void {
    const sup = this.selectedSupplier();
    if (sup) {
      if (sup.creditDays) {
        const d = new Date(this.billDate);
        d.setDate(d.getDate() + sup.creditDays);
        this.dueDate = d.toISOString().split('T')[0];
      }
      this.loadSupplierOrdersAndReceipts(sup.id);
    }
  }

  loadSupplierOrdersAndReceipts(supplierId: string): void {
    this.procurementService.getOrders(supplierId).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.supplierPurchaseOrders.set(res.data);
        }
      }
    });

    this.procurementService.getReceipts(supplierId).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.supplierGoodsReceipts.set(res.data);
        }
      }
    });
  }

  onProductSelected(item: PurchaseBillLineDraft): void {
    const p = this.products().find(prod => prod.id === item.productId);
    if (p) {
      item.productName = p.name;
      item.productCode = p.code;
      item.unitCode = p.baseUnitCode || 'PCS';
      item.unitPrice = p.purchasePrice || 0;
      item.hsnCode = p.hsnCode || '';
      item.taxPercent = p.gstRatePercent ?? 18;
    }
    this.recalculateLine(item);
  }

  recalculateLine(item: PurchaseBillLineDraft): void {
    const qty = Number(item.quantity) || 0;
    const price = Number(item.unitPrice) || 0;
    const disc = Number(item.discountPercent) || 0;
    const taxRate = Number(item.taxPercent) || 0;

    const gross = qty * price;
    const discountAmt = (gross * disc) / 100;
    const taxable = Math.max(0, gross - discountAmt);
    item.taxableAmount = Math.round(taxable * 100) / 100;

    item.taxAmount = Math.round(((item.taxableAmount * taxRate) / 100) * 100) / 100;
    item.lineTotal = Math.round((item.taxableAmount + item.taxAmount) * 100) / 100;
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
    if (!this.selectedBranchId || !this.selectedSupplierId || !this.supplierInvoiceNumber.trim()) {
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

  saveBill(postImmediately: boolean): void {
    if (!this.isFormValid()) {
      this.toastService.showWarning('Please provide Branch, Supplier, Supplier Invoice Number, and valid line items.');
      return;
    }

    this.isSubmitting.set(true);

    const items: CreatePurchaseBillItemRequest[] = this.lineItems.map(it => ({
      productId: it.productId,
      quantity: it.quantity,
      unitCode: it.unitCode,
      unitPrice: it.unitPrice,
      discountPercent: it.discountPercent,
      taxPercent: it.taxPercent
    }));

    const req: CreatePurchaseBillRequest = {
      branchId: this.selectedBranchId,
      supplierId: this.selectedSupplierId,
      supplierInvoiceNumber: this.supplierInvoiceNumber.trim(),
      billDate: this.billDate,
      dueDate: this.dueDate,
      goodsReceiptNoteId: this.selectedGoodsReceiptNoteId || undefined,
      purchaseOrderId: this.selectedPurchaseOrderId || undefined,
      currency: this.currency,
      notes: this.notes || undefined,
      items
    };

    this.procurementService.createBill(req).subscribe({
      next: res => {
        if (res.success && res.data) {
          const billId = res.data.id;
          const billNum = res.data.billNumber;

          if (postImmediately) {
            this.procurementService.postBill(billId).subscribe({
              next: () => {
                this.isSubmitting.set(false);
                this.toastService.showSuccess(`Purchase Bill ${billNum} created and posted to general ledger successfully!`);
                this.router.navigate(['/procurement/bills']);
              },
              error: () => {
                this.isSubmitting.set(false);
                this.toastService.showWarning(`Purchase Bill ${billNum} saved as Draft, but automatic posting failed.`);
                this.router.navigate(['/procurement/bills']);
              }
            });
          } else {
            this.isSubmitting.set(false);
            this.toastService.showSuccess(`Draft Purchase Bill ${billNum} saved successfully.`);
            this.router.navigate(['/procurement/bills']);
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
