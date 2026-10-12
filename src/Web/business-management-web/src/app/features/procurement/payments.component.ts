import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ProcurementService } from '../../core/services/procurement.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { SupplierPayment, PaymentMethod, CreateSupplierPaymentRequest, PurchaseBill } from '../../core/models/procurement.models';
import { Party, Branch } from '../../core/models/master-data.models';

interface BillAllocationRow {
  bill: PurchaseBill;
  allocatedAmount: number;
}

@Component({
  selector: 'app-supplier-payments',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Supplier Payments & Disbursements</h1>
          <p class="page-subtitle">Record vendor payment vouchers, settle open purchase bills, and track transaction references</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canCreate()" class="btn btn-primary" (click)="openCreateModal()" id="btn-make-payment">
            <span>+ Make Payment Voucher</span>
          </button>
        </div>
      </div>

      <!-- Filter Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="supplierFilter" (change)="loadPayments()" id="select-supplier-filter">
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
          <p>Loading payment vouchers...</p>
        </div>

        <div *ngIf="!isLoading() && payments().length === 0" class="empty-state">
          <div class="empty-icon">💳</div>
          <h3>No payments recorded</h3>
          <p>Disburse payments against posted purchase bills to settle vendor balances.</p>
        </div>

        <div *ngIf="!isLoading() && payments().length > 0" class="table-responsive">
          <table class="data-table">
            <thead>
              <tr>
                <th>Voucher No.</th>
                <th>Supplier</th>
                <th>Branch</th>
                <th>Payment Date</th>
                <th>Payment Mode</th>
                <th>Bank / UTR Ref</th>
                <th>Amount Paid</th>
                <th>Allocated Bills</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let p of payments()">
                <td>
                  <span class="mono-badge font-bold">{{ p.paymentNumber }}</span>
                </td>
                <td>
                  <div class="cell-main">{{ p.supplierName }}</div>
                </td>
                <td>
                  <div class="cell-sub">{{ p.branchName }}</div>
                </td>
                <td>{{ p.paymentDate | date:'mediumDate' }}</td>
                <td>
                  <span class="badge badge-dim">{{ p.paymentMethodName }}</span>
                </td>
                <td>
                  <span class="mono text-xs">{{ p.referenceNumber || 'N/A' }}</span>
                </td>
                <td>
                  <span class="font-bold text-success">₹{{ p.amount | number:'1.2-2' }}</span>
                </td>
                <td>
                  <div *ngFor="let a of p.allocations" class="text-xs">
                    <span class="mono">{{ a.billNumber }}</span>: ₹{{ a.allocatedAmount | number:'1.2-2' }}
                  </div>
                </td>
                <td class="text-right actions-cell">
                  <button class="btn-icon" (click)="selectedPayment = p" title="View Voucher Details">
                    👁️
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Make Payment Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-container glass-panel modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2>Create Supplier Payment Voucher</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="savePayment()" class="modal-body">
            <div class="form-row">
              <div class="form-group col-6">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newPayment.branchId" name="branchId" required>
                  <option value="" disabled>Select Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }} ({{ b.code }})</option>
                </select>
              </div>

              <div class="form-group col-6">
                <label>Supplier *</label>
                <select class="form-control" [(ngModel)]="newPayment.supplierId" name="supplierId" (change)="onSupplierChanged()" required>
                  <option value="" disabled>Select Supplier</option>
                  <option *ngFor="let s of suppliers()" [value]="s.id">{{ s.name }} ({{ s.code }})</option>
                </select>
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-4">
                <label>Payment Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newPayment.paymentDate" name="paymentDate" required />
              </div>

              <div class="form-group col-4">
                <label>Payment Method *</label>
                <select class="form-control" [(ngModel)]="newPayment.paymentMethod" name="paymentMethod" required>
                  <option [ngValue]="1">Bank Transfer (NEFT/RTGS)</option>
                  <option [ngValue]="2">Cash</option>
                  <option [ngValue]="3">Cheque</option>
                  <option [ngValue]="4">UPI</option>
                </select>
              </div>

              <div class="form-group col-4">
                <label>UTR / Cheque / Bank Ref</label>
                <input type="text" class="form-control" [(ngModel)]="newPayment.referenceNumber" name="referenceNumber" placeholder="e.g. UTR-091823901" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group col-6">
                <label>Payment Voucher Amount (INR) *</label>
                <input type="number" class="form-control" [(ngModel)]="newPayment.amount" name="amount" min="0.01" step="0.01" required />
              </div>
              <div class="form-group col-6">
                <label>Allocated Amount</label>
                <div class="allocated-summary-box">
                  <span class="font-bold">Allocated: ₹{{ totalAllocated | number:'1.2-2' }}</span>
                  <span class="text-xs" [ngClass]="totalAllocated > newPayment.amount ? 'text-danger' : 'text-dim'">
                    (Remaining: ₹{{ (newPayment.amount - totalAllocated) | number:'1.2-2' }})
                  </span>
                </div>
              </div>
            </div>

            <!-- Open Bills Allocation Section -->
            <div class="line-items-section">
              <div class="section-title-bar">
                <div>
                  <h3>Open Purchase Bills for Supplier</h3>
                  <p class="text-xs text-dim">Allocate this disbursement against open bills to settle payables</p>
                </div>
              </div>

              <div *ngIf="allocationRows.length === 0" class="text-center" style="padding: 16px; color: var(--text-dim);">
                No open purchase bills with outstanding balance for this supplier.
              </div>

              <table *ngIf="allocationRows.length > 0" class="items-table">
                <thead>
                  <tr>
                    <th>Bill Number</th>
                    <th>Supplier Invoice</th>
                    <th>Bill Date</th>
                    <th>Total Bill</th>
                    <th>Balance Due</th>
                    <th style="width: 140px;">Allocate (₹)</th>
                    <th style="width: 80px;">Action</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let row of allocationRows">
                    <td><span class="mono-badge">{{ row.bill.billNumber }}</span></td>
                    <td>{{ row.bill.supplierInvoiceNumber }}</td>
                    <td>{{ row.bill.billDate | date:'shortDate' }}</td>
                    <td>₹{{ row.bill.totalAmount | number:'1.2-2' }}</td>
                    <td class="font-bold text-highlight">₹{{ row.bill.balanceDue | number:'1.2-2' }}</td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="row.allocatedAmount" [name]="'alloc_' + row.bill.id" (input)="recalculateAllocations()" min="0" [max]="row.bill.balanceDue" step="0.01" />
                    </td>
                    <td>
                      <button type="button" class="btn btn-sm btn-secondary" (click)="settleFull(row)">Settle Full</button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="form-group" style="margin-top: 15px;">
              <label>Notes</label>
              <textarea class="form-control" [(ngModel)]="newPayment.notes" name="notes" rows="2" placeholder="Bank remarks, remittance info..."></textarea>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSaving || newPayment.amount <= 0 || totalAllocated > newPayment.amount">
                <span *ngIf="isSaving">Recording...</span>
                <span *ngIf="!isSaving">Record Payment Voucher</span>
              </button>
            </div>
          </form>
        </div>
      </div>

      <!-- View Voucher Details Modal -->
      <div *ngIf="selectedPayment" class="modal-backdrop" (click)="selectedPayment = null">
        <div class="modal-container glass-panel" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <div>
              <h2>Payment Voucher {{ selectedPayment.paymentNumber }}</h2>
              <span class="badge badge-success">Completed</span>
            </div>
            <button class="close-btn" (click)="selectedPayment = null">✕</button>
          </div>

          <div class="modal-body">
            <div class="info-grid">
              <div><span class="info-label">Supplier:</span> {{ selectedPayment.supplierName }}</div>
              <div><span class="info-label">Branch:</span> {{ selectedPayment.branchName }}</div>
              <div><span class="info-label">Payment Date:</span> {{ selectedPayment.paymentDate | date:'mediumDate' }}</div>
              <div><span class="info-label">Mode:</span> {{ selectedPayment.paymentMethodName }}</div>
              <div><span class="info-label">Ref Number:</span> {{ selectedPayment.referenceNumber || 'N/A' }}</div>
              <div><span class="info-label">Total Amount:</span> <span class="font-bold text-success">₹{{ selectedPayment.amount | number:'1.2-2' }}</span></div>
            </div>

            <h3 style="margin: 20px 0 10px;">Bill Allocations</h3>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Bill Number</th>
                  <th>Supplier Invoice</th>
                  <th>Allocated Amount</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let a of selectedPayment.allocations">
                  <td><span class="mono">{{ a.billNumber }}</span></td>
                  <td>{{ a.supplierInvoiceNumber }}</td>
                  <td class="font-bold text-success">₹{{ a.allocatedAmount | number:'1.2-2' }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button type="button" class="btn btn-secondary" (click)="selectedPayment = null">Close</button>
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
    .btn-icon { background: transparent; border: none; cursor: pointer; font-size: 1rem; padding: 4px 6px; border-radius: 4px; }
    .btn-icon:hover { background: rgba(255, 255, 255, 0.1); }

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
    .allocated-summary-box { padding: 8px 12px; background: rgba(255, 255, 255, 0.04); border-radius: 6px; display: flex; justify-content: space-between; align-items: center; }
    .info-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 12px; background: rgba(255, 255, 255, 0.02); padding: 16px; border-radius: 8px; }
    .info-label { color: var(--text-dim); font-size: 0.8125rem; margin-right: 6px; }
    .loading-state, .empty-state { padding: 48px; text-align: center; }
    .empty-icon { font-size: 2.5rem; margin-bottom: 12px; }
    .spinner { width: 32px; height: 32px; border: 3px solid rgba(255, 255, 255, 0.1); border-top-color: var(--accent); border-radius: 50%; animation: spin 1s infinite linear; margin: 0 auto 16px; }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class SupplierPaymentsComponent implements OnInit {
  private readonly procurementService = inject(ProcurementService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly payments = signal<SupplierPayment[]>([]);
  readonly suppliers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);

  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  supplierFilter: string | null = null;
  isModalOpen = signal<boolean>(false);
  isSaving = false;
  selectedPayment: SupplierPayment | null = null;

  newPayment: {
    branchId: string;
    supplierId: string;
    paymentDate: string;
    amount: number;
    paymentMethod: PaymentMethod;
    referenceNumber: string;
    notes: string;
  } = {
    branchId: '',
    supplierId: '',
    paymentDate: new Date().toISOString().substring(0, 10),
    amount: 0,
    paymentMethod: PaymentMethod.BankTransfer,
    referenceNumber: '',
    notes: ''
  };

  allocationRows: BillAllocationRow[] = [];
  totalAllocated = 0;

  readonly canCreate = () => this.authService.hasPermission('PAYMENT_CREATE');

  ngOnInit(): void {
    this.loadPayments();
    this.loadDropdowns();
  }

  loadPayments(): void {
    this.isLoading.set(true);
    this.procurementService.getPayments(this.supplierFilter || undefined).subscribe({
      next: res => {
        this.payments.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load payments');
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
  }

  openCreateModal(): void {
    this.newPayment = {
      branchId: this.branches().length > 0 ? this.branches()[0].id : '',
      supplierId: this.suppliers().length > 0 ? this.suppliers()[0].id : '',
      paymentDate: new Date().toISOString().substring(0, 10),
      amount: 0,
      paymentMethod: PaymentMethod.BankTransfer,
      referenceNumber: '',
      notes: ''
    };
    this.onSupplierChanged();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  onSupplierChanged(): void {
    if (!this.newPayment.supplierId) {
      this.allocationRows = [];
      return;
    }

    // Load open bills for this supplier (status Posted = 2 or PartiallyPaid = 3)
    this.procurementService.getBills(this.newPayment.supplierId).subscribe(res => {
      const openBills = (res.data || []).filter(b => b.balanceDue > 0);
      this.allocationRows = openBills.map(b => ({
        bill: b,
        allocatedAmount: 0
      }));
      this.recalculateAllocations();
    });
  }

  settleFull(row: BillAllocationRow): void {
    row.allocatedAmount = row.bill.balanceDue;
    this.recalculateAllocations();
    if (this.newPayment.amount < this.totalAllocated) {
      this.newPayment.amount = this.totalAllocated;
    }
  }

  recalculateAllocations(): void {
    this.totalAllocated = this.allocationRows.reduce((sum, r) => sum + (r.allocatedAmount || 0), 0);
  }

  savePayment(): void {
    if (!this.newPayment.branchId || !this.newPayment.supplierId || this.newPayment.amount <= 0) {
      this.errorMessage.set('Please fill all required fields with a valid payment amount.');
      return;
    }

    if (this.totalAllocated > this.newPayment.amount) {
      this.errorMessage.set(`Total allocated (₹${this.totalAllocated}) cannot exceed payment amount (₹${this.newPayment.amount}).`);
      return;
    }

    this.isSaving = true;
    const req: CreateSupplierPaymentRequest = {
      branchId: this.newPayment.branchId,
      supplierId: this.newPayment.supplierId,
      paymentDate: new Date(this.newPayment.paymentDate).toISOString(),
      amount: this.newPayment.amount,
      paymentMethod: this.newPayment.paymentMethod,
      referenceNumber: this.newPayment.referenceNumber,
      notes: this.newPayment.notes,
      allocations: this.allocationRows
        .filter(r => r.allocatedAmount > 0)
        .map(r => ({
          purchaseBillId: r.bill.id,
          allocatedAmount: r.allocatedAmount
        }))
    };

    this.procurementService.createPayment(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Payment voucher recorded successfully.');
        this.loadPayments();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to record payment');
      }
    });
  }
}
