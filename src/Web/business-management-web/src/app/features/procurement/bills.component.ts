import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ProcurementService } from '../../core/services/procurement.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { DocumentsService } from '../../core/services/documents.service';
import { PurchaseBill, PurchaseBillStatus, CreatePurchaseBillRequest, CreatePurchaseBillItemRequest, GoodsReceipt } from '../../core/models/procurement.models';
import { Party, Product, Branch } from '../../core/models/master-data.models';

interface BillItemForm {
  productId: string;
  quantity: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  lineTotal: number;
}

@Component({
  selector: 'app-purchase-bills',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Vendor Purchase Bills</h1>
          <p class="page-subtitle">Process incoming supplier tax invoices, verify GST split (CGST/SGST/IGST), and manage payables</p>
        </div>
        <div class="header-actions">
          <a *ngIf="canCreate()" routerLink="/procurement/bills/new" class="btn btn-primary" id="btn-create-bill">
            <span>+ Enter Supplier Bill</span>
          </a>
        </div>
      </div>

      <!-- Filter Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadBills()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Posted (Payable Created)</option>
            <option [ngValue]="3">Partially Paid</option>
            <option [ngValue]="4">Paid in Full</option>
            <option [ngValue]="5">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="supplierFilter" (change)="loadBills()" id="select-supplier-filter">
            <option [ngValue]="null">All Suppliers</option>
            <option *ngFor="let s of suppliers()" [ngValue]="s.id">{{ s.name }}</option>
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
          <p>Loading purchase bills...</p>
        </div>

        <div *ngIf="!isLoading() && bills().length === 0" class="empty-state">
          <div class="empty-icon">🧾</div>
          <h3>No purchase bills recorded</h3>
          <p>Enter supplier invoices to generate payables and track tax credits.</p>
        </div>

        <div *ngIf="!isLoading() && bills().length > 0" class="table-responsive">
          <table class="data-table">
            <thead>
              <tr>
                <th>Bill / Invoice No.</th>
                <th>Supplier</th>
                <th>Bill Date</th>
                <th>Due Date</th>
                <th>Tax Breakdown</th>
                <th>Total Bill</th>
                <th>Balance Due</th>
                <th>Status</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let bill of bills()">
                <td>
                  <span class="mono-badge font-bold">{{ bill.billNumber }}</span>
                  <div class="text-xs text-dim">Inv: {{ bill.supplierInvoiceNumber }}</div>
                </td>
                <td>
                  <div class="cell-main">{{ bill.supplierName }}</div>
                  <div class="text-xs text-dim">{{ bill.branchName }}</div>
                </td>
                <td>{{ bill.billDate | date:'mediumDate' }}</td>
                <td>
                  <span [ngClass]="isOverdue(bill.dueDate, bill.balanceDue) ? 'text-danger font-bold' : ''">
                    {{ bill.dueDate | date:'mediumDate' }}
                  </span>
                </td>
                <td>
                  <div *ngIf="bill.igstAmount > 0" class="text-xs">
                    <span class="tag-tax">IGST: ₹{{ bill.igstAmount | number:'1.2-2' }}</span>
                  </div>
                  <div *ngIf="bill.cgstAmount > 0" class="text-xs">
                    <span class="tag-tax">CGST: ₹{{ bill.cgstAmount | number:'1.2-2' }}</span>
                    <span class="tag-tax">SGST: ₹{{ bill.sgstAmount | number:'1.2-2' }}</span>
                  </div>
                </td>
                <td>
                  <span class="font-bold">₹{{ bill.totalAmount | number:'1.2-2' }}</span>
                </td>
                <td>
                  <span class="font-bold" [ngClass]="bill.balanceDue > 0 ? 'text-highlight' : 'text-success'">
                    ₹{{ bill.balanceDue | number:'1.2-2' }}
                  </span>
                </td>
                <td>
                  <span class="status-badge" [ngClass]="getStatusClass(bill.status)">
                    {{ bill.statusName }}
                  </span>
                </td>
                <td class="text-right actions-cell">
                  <!-- Post Bill Action -->
                  <button *ngIf="bill.status === 1 && canPost()" class="btn-icon success" (click)="postBill(bill)" title="Post Bill & Lock">
                    🔒
                  </button>
                  <!-- Download PDF Action -->
                  <button class="btn-icon" (click)="downloadPdf(bill)" title="Download Purchase Bill PDF">
                    📄
                  </button>
                  <!-- View Details Action -->
                  <button class="btn-icon" (click)="selectedBill = bill" title="View Details">
                    👁️
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Create Bill Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2>Enter Supplier Purchase Invoice</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveBill()" class="modal-body">
            <div class="form-row">
              <div class="form-group col-6">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newBill.branchId" name="branchId" (change)="onTaxJurisdictionChange()" required>
                  <option value="" disabled>Select Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }} (State: {{ b.stateCode || 'NA' }})</option>
                </select>
              </div>

              <div class="form-group col-6">
                <label>Supplier *</label>
                <select class="form-control" [(ngModel)]="newBill.supplierId" name="supplierId" (change)="onTaxJurisdictionChange()" required>
                  <option value="" disabled>Select Supplier</option>
                  <option *ngFor="let s of suppliers()" [value]="s.id">{{ s.name }} (State: {{ s.stateCode || 'NA' }})</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-4">
                <label>Supplier Invoice Number *</label>
                <input type="text" class="form-control" [(ngModel)]="newBill.supplierInvoiceNumber" name="supplierInvoiceNumber" placeholder="Physical invoice # (e.g. INV-9021)" required />
              </div>
              <div class="form-group col-4">
                <label>Invoice Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newBill.billDate" name="billDate" required />
              </div>
              <div class="form-group col-4">
                <label>Due Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newBill.dueDate" name="dueDate" required />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Link Goods Receipt Note (GRN) (Optional)</label>
                <select class="form-control" [(ngModel)]="newBill.goodsReceiptNoteId" name="goodsReceiptNoteId" (change)="onGrnSelected()">
                  <option [ngValue]="undefined">Direct Bill (No GRN)</option>
                  <option *ngFor="let g of availableGrns()" [value]="g.id">{{ g.grnNumber }} - {{ g.supplierName }} ({{ g.receivedDate | date:'shortDate' }})</option>
                </select>
              </div>

              <div class="form-group col-6">
                <label>Tax Jurisdiction Detected</label>
                <div class="tax-jurisdiction-box">
                  <span *ngIf="isIntrastate" class="badge-success">Intrastate (CGST + SGST Split)</span>
                  <span *ngIf="!isIntrastate" class="badge-info">Interstate (IGST Applied)</span>
                </div>
              </div>
            </div>

            <!-- Items Table -->
            <div class="line-items-section">
              <div class="section-title-bar">
                <h3>Billed Materials</h3>
                <button type="button" class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Item</button>
              </div>

              <table class="items-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 120px;">Qty *</th>
                    <th style="width: 80px;">Unit</th>
                    <th style="width: 120px;">Price (₹) *</th>
                    <th style="width: 80px;">Disc %</th>
                    <th style="width: 80px;">GST %</th>
                    <th style="width: 130px;">Total (₹)</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of billItems; let i = index">
                    <td>
                      <select class="form-control form-control-sm" [(ngModel)]="item.productId" name="itemProduct_{{i}}" (change)="onProductSelected(item)" required>
                        <option value="" disabled>Select Product</option>
                        <option *ngFor="let p of products()" [value]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="item.quantity" name="itemQty_{{i}}" (input)="recalculateLine(item)" min="0.0001" step="any" required />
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
                      <button type="button" class="btn-icon danger" (click)="removeLineItem(i)" *ngIf="billItems.length > 1">✕</button>
                    </td>
                  </tr>
                </tbody>
              </table>

              <!-- Totals Breakdown -->
              <div class="order-summary-box">
                <div class="summary-line"><span>Taxable Subtotal:</span> <span>₹{{ billSubTotal | number:'1.2-2' }}</span></div>
                <div *ngIf="isIntrastate" class="summary-line"><span>CGST:</span> <span>₹{{ billCgstTotal | number:'1.2-2' }}</span></div>
                <div *ngIf="isIntrastate" class="summary-line"><span>SGST:</span> <span>₹{{ billSgstTotal | number:'1.2-2' }}</span></div>
                <div *ngIf="!isIntrastate" class="summary-line"><span>IGST:</span> <span>₹{{ billIgstTotal | number:'1.2-2' }}</span></div>
                <div class="summary-line grand-total"><span>Total Bill Amount:</span> <span>₹{{ billGrandTotal | number:'1.2-2' }}</span></div>
              </div>
            </div>

            <div class="form-group" style="margin-top: 15px;">
              <label>Notes</label>
              <textarea class="form-control" [(ngModel)]="newBill.notes" name="notes" rows="2" placeholder="e-Way bill number, transporter name..."></textarea>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSaving || billItems.length === 0">
                <span *ngIf="isSaving">Saving...</span>
                <span *ngIf="!isSaving">Save Supplier Bill</span>
              </button>
            </div>
          </form>
        </div>
      </div>

      <!-- View Bill Modal -->
      <div *ngIf="selectedBill" class="modal-backdrop" (click)="selectedBill = null">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <div>
              <h2>Bill {{ selectedBill.billNumber }}</h2>
              <span class="status-badge" [ngClass]="getStatusClass(selectedBill.status)">{{ selectedBill.statusName }}</span>
            </div>
            <button class="close-btn" (click)="selectedBill = null">✕</button>
          </div>

          <div class="modal-body">
            <div class="info-grid">
              <div><span class="info-label">Supplier:</span> {{ selectedBill.supplierName }}</div>
              <div><span class="info-label">Supplier Invoice:</span> {{ selectedBill.supplierInvoiceNumber }}</div>
              <div><span class="info-label">Bill Date:</span> {{ selectedBill.billDate | date:'mediumDate' }}</div>
              <div><span class="info-label">Due Date:</span> {{ selectedBill.dueDate | date:'mediumDate' }}</div>
              <div><span class="info-label">Total Amount:</span> ₹{{ selectedBill.totalAmount | number:'1.2-2' }}</div>
              <div><span class="info-label">Paid Amount:</span> ₹{{ selectedBill.paidAmount | number:'1.2-2' }}</div>
              <div><span class="info-label">Balance Due:</span> ₹{{ selectedBill.balanceDue | number:'1.2-2' }}</div>
              <div><span class="info-label">GRN Ref:</span> {{ selectedBill.goodsReceiptNumber || 'Direct' }}</div>
            </div>

            <h3 style="margin: 20px 0 10px;">Line Items</h3>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Quantity</th>
                  <th>Price</th>
                  <th>Tax</th>
                  <th>Total</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedBill.items">
                  <td>{{ item.productName }} <span class="mono text-dim">({{ item.productCode }})</span></td>
                  <td>{{ item.quantity }} {{ item.unitCode }}</td>
                  <td>₹{{ item.unitPrice | number:'1.2-2' }}</td>
                  <td>₹{{ item.totalTaxAmount | number:'1.2-2' }}</td>
                  <td class="font-bold">₹{{ item.lineTotal | number:'1.2-2' }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button type="button" class="btn btn-primary" (click)="downloadPdf(selectedBill!)">📄 Download Bill PDF</button>
            <button type="button" class="btn btn-secondary" (click)="selectedBill = null">Close</button>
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
    .tag-tax { background: rgba(255, 255, 255, 0.05); padding: 2px 6px; border-radius: 4px; margin-right: 4px; }
    .status-badge { display: inline-block; padding: 4px 10px; border-radius: 12px; font-size: 0.75rem; font-weight: 600; }
    .status-draft { background: rgba(148, 163, 184, 0.2); color: #94a3b8; }
    .status-posted { background: rgba(59, 130, 246, 0.2); color: #60a5fa; }
    .status-partially { background: rgba(245, 158, 11, 0.2); color: #fbbf24; }
    .status-paid { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .status-cancelled { background: rgba(239, 68, 68, 0.2); color: #f87171; }

    .btn-icon { background: transparent; border: none; cursor: pointer; font-size: 1rem; padding: 4px 6px; border-radius: 4px; }
    .btn-icon:hover { background: rgba(255, 255, 255, 0.1); }
    .btn-icon.success:hover { background: rgba(16, 185, 129, 0.2); }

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
    .order-summary-box { width: 280px; margin-left: auto; margin-top: 16px; display: flex; flex-direction: column; gap: 6px; font-size: 0.875rem; }
    .summary-line { display: flex; justify-content: space-between; color: var(--text-muted); }
    .grand-total { font-size: 1.05rem; font-weight: 700; color: #fff; border-top: 1px solid var(--border-color); padding-top: 6px; }
    .tax-jurisdiction-box { padding: 8px 12px; background: rgba(255, 255, 255, 0.04); border-radius: 6px; display: flex; align-items: center; }
    .badge-success { color: #34d399; font-weight: 600; font-size: 0.8125rem; }
    .badge-info { color: #60a5fa; font-weight: 600; font-size: 0.8125rem; }
    .info-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 12px; background: rgba(255, 255, 255, 0.02); padding: 16px; border-radius: 8px; }
    .info-label { color: var(--text-dim); font-size: 0.8125rem; margin-right: 6px; }
    .loading-state, .empty-state { padding: 48px; text-align: center; }
    .empty-icon { font-size: 2.5rem; margin-bottom: 12px; }
    .spinner { width: 32px; height: 32px; border: 3px solid rgba(255, 255, 255, 0.1); border-top-color: var(--accent); border-radius: 50%; animation: spin 1s infinite linear; margin: 0 auto 16px; }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class PurchaseBillsComponent implements OnInit {
  private readonly procurementService = inject(ProcurementService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);
  private readonly documentsService = inject(DocumentsService);

  readonly bills = signal<PurchaseBill[]>([]);
  readonly suppliers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly products = signal<Product[]>([]);
  readonly availableGrns = signal<GoodsReceipt[]>([]);

  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  statusFilter: number | null = null;
  supplierFilter: string | null = null;
  isModalOpen = signal<boolean>(false);
  isSaving = false;
  selectedBill: PurchaseBill | null = null;
  isIntrastate = true;

  newBill: {
    branchId: string;
    supplierId: string;
    supplierInvoiceNumber: string;
    billDate: string;
    dueDate: string;
    goodsReceiptNoteId?: string;
    currency: string;
    notes: string;
  } = {
    branchId: '',
    supplierId: '',
    supplierInvoiceNumber: '',
    billDate: new Date().toISOString().substring(0, 10),
    dueDate: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().substring(0, 10),
    goodsReceiptNoteId: undefined,
    currency: 'INR',
    notes: ''
  };

  billItems: BillItemForm[] = [];
  billSubTotal = 0;
  billCgstTotal = 0;
  billSgstTotal = 0;
  billIgstTotal = 0;
  billGrandTotal = 0;

  readonly canCreate = () => this.authService.hasPermission('BILL_CREATE');
  readonly canPost = () => this.authService.hasPermission('BILL_POST');

  ngOnInit(): void {
    this.loadBills();
    this.loadDropdowns();
  }

  loadBills(): void {
    this.isLoading.set(true);
    this.procurementService.getBills(this.supplierFilter || undefined, this.statusFilter || undefined).subscribe({
      next: res => {
        this.bills.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load purchase bills');
        this.isLoading.set(false);
      }
    });
  }

  loadDropdowns(): void {
    this.masterDataService.getParties(undefined, 2).subscribe(res => {
      this.suppliers.set(res.data || []);
      this.onTaxJurisdictionChange();
    });
    this.masterDataService.getBranches().subscribe(res => {
      this.branches.set(res.data || []);
      this.onTaxJurisdictionChange();
    });
    this.masterDataService.getProducts().subscribe(res => {
      this.products.set(res.data || []);
    });
    this.procurementService.getReceipts(undefined, undefined, 3).subscribe(res => { // Posted GRNs
      this.availableGrns.set(res.data || []);
    });
  }

  onTaxJurisdictionChange(): void {
    const branch = this.branches().find(b => b.id === this.newBill.branchId);
    const supplier = this.suppliers().find(s => s.id === this.newBill.supplierId);
    if (branch && supplier) {
      this.isIntrastate = !!branch.stateCode && !!supplier.stateCode && branch.stateCode === supplier.stateCode;
    } else {
      this.isIntrastate = true;
    }
    this.recalculateAll();
  }

  openCreateModal(): void {
    this.newBill = {
      branchId: this.branches().length > 0 ? this.branches()[0].id : '',
      supplierId: this.suppliers().length > 0 ? this.suppliers()[0].id : '',
      supplierInvoiceNumber: '',
      billDate: new Date().toISOString().substring(0, 10),
      dueDate: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().substring(0, 10),
      goodsReceiptNoteId: undefined,
      currency: 'INR',
      notes: ''
    };
    this.billItems = [];
    this.addLineItem();
    this.onTaxJurisdictionChange();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    const item: BillItemForm = {
      productId: firstProd?.id || '',
      quantity: 1000,
      unitCode: firstProd?.baseUnitCode || 'KG',
      unitPrice: firstProd?.purchasePrice || 100,
      discountPercent: 0,
      taxPercent: firstProd?.gstRatePercent || 18,
      lineTotal: 0
    };
    this.recalculateLine(item);
    this.billItems.push(item);
    this.recalculateAll();
  }

  removeLineItem(index: number): void {
    this.billItems.splice(index, 1);
    this.recalculateAll();
  }

  onProductSelected(item: BillItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    if (prod) {
      item.unitCode = prod.baseUnitCode;
      item.unitPrice = prod.purchasePrice;
      item.taxPercent = prod.gstRatePercent;
      this.recalculateLine(item);
      this.recalculateAll();
    }
  }

  onGrnSelected(): void {
    if (!this.newBill.goodsReceiptNoteId) return;
    const grn = this.availableGrns().find(g => g.id === this.newBill.goodsReceiptNoteId);
    if (grn) {
      this.newBill.supplierId = grn.supplierId;
      this.newBill.branchId = grn.branchId;
      this.onTaxJurisdictionChange();

      this.billItems = grn.items.map(item => {
        const prod = this.products().find(p => p.id === item.productId);
        const formItem: BillItemForm = {
          productId: item.productId,
          quantity: item.receivedQty,
          unitCode: item.unitCode,
          unitPrice: prod?.purchasePrice || 100,
          discountPercent: 0,
          taxPercent: prod?.gstRatePercent || 18,
          lineTotal: 0
        };
        this.recalculateLine(formItem);
        return formItem;
      });
      this.recalculateAll();
    }
  }

  recalculateLine(item: BillItemForm): void {
    const gross = (item.quantity || 0) * (item.unitPrice || 0);
    const disc = gross * ((item.discountPercent || 0) / 100);
    const taxable = gross - disc;
    const tax = taxable * ((item.taxPercent || 0) / 100);
    item.lineTotal = taxable + tax;
    this.recalculateAll();
  }

  recalculateAll(): void {
    let sub = 0;
    let tax = 0;
    for (const item of this.billItems) {
      const gross = (item.quantity || 0) * (item.unitPrice || 0);
      const disc = gross * ((item.discountPercent || 0) / 100);
      const taxable = gross - disc;
      sub += taxable;
      tax += taxable * ((item.taxPercent || 0) / 100);
    }

    this.billSubTotal = sub;
    if (this.isIntrastate) {
      this.billCgstTotal = tax / 2;
      this.billSgstTotal = tax / 2;
      this.billIgstTotal = 0;
    } else {
      this.billCgstTotal = 0;
      this.billSgstTotal = 0;
      this.billIgstTotal = tax;
    }
    this.billGrandTotal = sub + tax;
  }

  saveBill(): void {
    if (!this.newBill.branchId || !this.newBill.supplierId || !this.newBill.supplierInvoiceNumber || this.billItems.length === 0) {
      this.errorMessage.set('Please fill all required fields and add at least one item.');
      return;
    }

    this.isSaving = true;
    const req: CreatePurchaseBillRequest = {
      branchId: this.newBill.branchId,
      supplierId: this.newBill.supplierId,
      supplierInvoiceNumber: this.newBill.supplierInvoiceNumber,
      billDate: new Date(this.newBill.billDate).toISOString(),
      dueDate: new Date(this.newBill.dueDate).toISOString(),
      goodsReceiptNoteId: this.newBill.goodsReceiptNoteId || undefined,
      currency: this.newBill.currency,
      notes: this.newBill.notes,
      items: this.billItems.map(i => ({
        productId: i.productId,
        quantity: i.quantity,
        unitCode: i.unitCode,
        unitPrice: i.unitPrice,
        discountPercent: i.discountPercent,
        taxPercent: i.taxPercent
      }))
    };

    this.procurementService.createBill(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Supplier bill created successfully.');
        this.loadBills();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save purchase bill');
      }
    });
  }

  postBill(bill: PurchaseBill): void {
    if (!confirm(`Are you sure you want to post bill ${bill.billNumber}? This will lock the invoice details and commit payable balance of ₹${bill.totalAmount}.`)) {
      return;
    }

    this.procurementService.postBill(bill.id).subscribe({
      next: () => {
        this.successMessage.set(`Bill ${bill.billNumber} posted successfully. Payable recorded!`);
        this.loadBills();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Post failed')
    });
  }

  isOverdue(dueDateStr: string, balanceDue: number): boolean {
    if (balanceDue <= 0) return false;
    return new Date(dueDateStr) < new Date();
  }

  downloadPdf(bill: PurchaseBill): void {
    this.documentsService.downloadBillPdf(bill.id, bill.billNumber).subscribe({
      next: blob => {
        this.documentsService.triggerDownload(blob, `Bill_${bill.billNumber}.pdf`);
      },
      error: () => {
        this.errorMessage.set('Failed to download bill PDF.');
      }
    });
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-posted';
      case 3: return 'status-partially';
      case 4: return 'status-paid';
      case 5: return 'status-cancelled';
      default: return 'status-draft';
    }
  }
}
