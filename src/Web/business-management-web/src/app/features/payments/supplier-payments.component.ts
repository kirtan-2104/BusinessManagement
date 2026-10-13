import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PaymentService } from '../../core/services/payment.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ProcurementService } from '../../core/services/procurement.service';
import {
  SupplierPayment,
  PaymentMethod,
  CreateSupplierPaymentRequest,
  ReversePaymentRequest
} from '../../core/models/payment.models';
import { Party, Branch } from '../../core/models/master-data.models';
import { PurchaseBill } from '../../core/models/procurement.models';

@Component({
  selector: 'app-supplier-payments',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Supplier Payments & Settlements</h1>
          <p class="page-subtitle">Disbursements, multi-bill allocation, unallocated advance credits, and voucher reversals</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-payment">
            <span>+ Record Supplier Payment</span>
          </button>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="supplierFilter" (change)="loadPayments()" id="select-supplier-filter">
            <option value="">All Suppliers</option>
            <option *ngFor="let s of suppliers()" [value]="s.id">{{ s.name }} ({{ s.code }})</option>
          </select>
        </div>
        <div class="filter-stats">
          <span class="badge badge-info">{{ payments().length }} Vouchers</span>
          <span class="stat-highlight">Total Paid: ₹{{ totalDisbursed() | number:'1.2-2' }}</span>
        </div>
      </div>

      <!-- Payments Table -->
      <div class="glass-panel table-card">
        <div class="table-responsive">
          <table class="data-table" id="table-supplier-payments">
            <thead>
              <tr>
                <th>Voucher #</th>
                <th>Date</th>
                <th>Supplier</th>
                <th>Branch</th>
                <th>Method</th>
                <th>Amount</th>
                <th>Allocated</th>
                <th>Advance Credit</th>
                <th>Status</th>
                <th>Reference</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let p of payments()" [class.row-reversed]="p.isReversed">
                <td class="font-mono font-bold">{{ p.paymentNumber }}</td>
                <td>{{ p.paymentDate | date:'mediumDate' }}</td>
                <td class="font-medium">{{ p.supplierName }}</td>
                <td><span class="branch-tag">{{ p.branchName || 'Main' }}</span></td>
                <td><span class="method-tag">{{ p.paymentMethodName }}</span></td>
                <td class="font-bold text-amount">₹{{ p.amount | number:'1.2-2' }}</td>
                <td class="text-success">₹{{ p.allocatedAmount | number:'1.2-2' }}</td>
                <td [class.text-warning]="p.unallocatedAmount > 0">₹{{ p.unallocatedAmount | number:'1.2-2' }}</td>
                <td>
                  <span class="badge" [ngClass]="p.isReversed ? 'badge-danger' : 'badge-success'">
                    {{ p.isReversed ? 'Reversed' : 'Settled' }}
                  </span>
                </td>
                <td class="text-muted text-sm">{{ p.referenceNumber || '—' }}</td>
                <td>
                  <div class="action-buttons">
                    <button class="btn btn-sm btn-ghost" (click)="viewDetails(p)" title="View Details">
                      Details
                    </button>
                    <button *ngIf="!p.isReversed" class="btn btn-sm btn-danger-ghost" (click)="openReverseModal(p)" title="Reverse Voucher">
                      Reverse
                    </button>
                  </div>
                </td>
              </tr>
              <tr *ngIf="payments().length === 0">
                <td colspan="11" class="text-center py-5 text-muted">
                  No supplier payment vouchers recorded yet.
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Record Payment Modal -->
      <div class="modal-backdrop" *ngIf="showCreateModal()">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <h3>Record Supplier Payment Voucher</h3>
            <button class="btn-close" (click)="closeCreateModal()">&times;</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="formBranchId" id="input-payment-branch">
                  <option value="">Select Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }}</option>
                </select>
              </div>
              <div class="form-group">
                <label>Supplier *</label>
                <select class="form-control" [(ngModel)]="formSupplierId" (change)="onSupplierChanged()" id="input-payment-supplier">
                  <option value="">Select Supplier</option>
                  <option *ngFor="let s of suppliers()" [value]="s.id">{{ s.name }} ({{ s.code }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Payment Date *</label>
                <input type="date" class="form-control" [(ngModel)]="formPaymentDate" id="input-payment-date" />
              </div>
              <div class="form-group">
                <label>Payment Amount (₹) *</label>
                <input type="number" class="form-control" [(ngModel)]="formAmount" min="1" step="0.01" (input)="autoAllocate()" id="input-payment-amount" />
              </div>
              <div class="form-group">
                <label>Payment Method *</label>
                <select class="form-control" [(ngModel)]="formPaymentMethod" id="input-payment-method">
                  <option [ngValue]="PaymentMethod.BankTransfer">Bank Transfer (NEFT/RTGS/IMPS)</option>
                  <option [ngValue]="PaymentMethod.Cash">Cash</option>
                  <option [ngValue]="PaymentMethod.Cheque">Cheque</option>
                  <option [ngValue]="PaymentMethod.UPI">UPI</option>
                  <option [ngValue]="PaymentMethod.Card">Debit/Credit Card</option>
                </select>
              </div>
              <div class="form-group">
                <label>Reference # (Cheque / UTR / Txn ID)</label>
                <input type="text" class="form-control" [(ngModel)]="formReferenceNumber" placeholder="e.g. UTR-9876543210" id="input-payment-ref" />
              </div>
              <div class="form-group full-width">
                <label>Remarks / Notes</label>
                <textarea class="form-control" [(ngModel)]="formNotes" rows="2" placeholder="Optional settlement notes..."></textarea>
              </div>
            </div>

            <!-- Outstanding Bills Allocation Section -->
            <div class="section-divider mt-4">
              <h4>Allocate Against Outstanding Purchase Bills</h4>
              <p class="text-sm text-muted">Select open bills to deduct balance due. Excess amount will automatically be saved as supplier advance credit.</p>
            </div>

            <div class="bills-allocation-table mt-2" *ngIf="unpaidBills().length > 0; else noBills">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Bill #</th>
                    <th>Date</th>
                    <th>Supplier Invoice #</th>
                    <th>Total</th>
                    <th>Balance Due</th>
                    <th>Allocate (₹)</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let b of unpaidBills()">
                    <td class="font-mono">{{ b.billNumber }}</td>
                    <td>{{ b.billDate | date:'shortDate' }}</td>
                    <td>{{ b.supplierInvoiceNumber }}</td>
                    <td>₹{{ b.totalAmount | number:'1.2-2' }}</td>
                    <td class="font-bold text-danger">₹{{ b.balanceDue | number:'1.2-2' }}</td>
                    <td>
                      <input type="number" class="form-control form-control-sm" [(ngModel)]="billAllocations[b.id]"
                             [max]="b.balanceDue" min="0" step="0.01" (input)="validateAllocations()" />
                    </td>
                  </tr>
                </tbody>
              </table>
              <div class="allocation-summary mt-2">
                <span>Total Allocated: <strong>₹{{ totalAllocated() | number:'1.2-2' }}</strong></span>
                <span class="ml-4">Advance Credit: <strong class="text-warning">₹{{ unallocatedSurplus() | number:'1.2-2' }}</strong></span>
              </div>
            </div>
            <ng-template #noBills>
              <div class="empty-state-notice">
                <span>No outstanding purchase bills for this supplier. Full amount will be recorded as advance payment.</span>
              </div>
            </ng-template>

            <div class="alert alert-danger mt-3" *ngIf="errorMessage()">
              {{ errorMessage() }}
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateModal()">Cancel</button>
            <button class="btn btn-primary" (click)="submitPayment()" [disabled]="isSubmitting() || formAmount <= 0" id="btn-submit-payment">
              {{ isSubmitting() ? 'Saving...' : 'Post Payment Voucher' }}
            </button>
          </div>
        </div>
      </div>

      <!-- Reverse Modal -->
      <div class="modal-backdrop" *ngIf="showReverseModal()">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Reverse Supplier Payment Voucher</h3>
            <button class="btn-close" (click)="closeReverseModal()">&times;</button>
          </div>
          <div class="modal-body">
            <p>Are you sure you want to reverse voucher <strong>{{ selectedPayment()?.paymentNumber }}</strong> for ₹{{ selectedPayment()?.amount | number:'1.2-2' }}?</p>
            <p class="text-sm text-danger mt-1">This will automatically reinstate all allocated purchase bill balances and cancel supplier advance credit.</p>
            <div class="form-group mt-3">
              <label>Reversal Reason *</label>
              <textarea class="form-control" [(ngModel)]="reverseReason" rows="3" placeholder="Provide mandatory audit reason for reversal..."></textarea>
            </div>
            <div class="alert alert-danger mt-2" *ngIf="errorMessage()">
              {{ errorMessage() }}
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeReverseModal()">Cancel</button>
            <button class="btn btn-danger" (click)="confirmReverse()" [disabled]="isSubmitting() || !reverseReason.trim()" id="btn-confirm-reverse">
              {{ isSubmitting() ? 'Reversing...' : 'Confirm Reversal' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div class="modal-backdrop" *ngIf="showDetailsModal()">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <h3>Voucher Details: {{ selectedPayment()?.paymentNumber }}</h3>
            <button class="btn-close" (click)="closeDetailsModal()">&times;</button>
          </div>
          <div class="modal-body" *ngIf="selectedPayment() as p">
            <div class="details-grid">
              <div><span class="text-muted">Supplier:</span> <strong>{{ p.supplierName }}</strong></div>
              <div><span class="text-muted">Date:</span> <strong>{{ p.paymentDate | date:'mediumDate' }}</strong></div>
              <div><span class="text-muted">Amount:</span> <strong class="text-amount">₹{{ p.amount | number:'1.2-2' }}</strong></div>
              <div><span class="text-muted">Method:</span> <strong>{{ p.paymentMethodName }}</strong></div>
              <div><span class="text-muted">Allocated:</span> <strong class="text-success">₹{{ p.allocatedAmount | number:'1.2-2' }}</strong></div>
              <div><span class="text-muted">Advance:</span> <strong class="text-warning">₹{{ p.unallocatedAmount | number:'1.2-2' }}</strong></div>
              <div><span class="text-muted">Reference:</span> {{ p.referenceNumber || 'None' }}</div>
              <div><span class="text-muted">Created By:</span> {{ p.createdBy }} ({{ p.createdAt | date:'short' }})</div>
            </div>

            <div class="alert alert-danger mt-3" *ngIf="p.isReversed">
              <strong>VOUCHER REVERSED</strong> on {{ p.reversedAt | date:'medium' }} by {{ p.reversedBy }}.<br />
              <em>Reason: {{ p.reversalReason }}</em>
            </div>

            <h4 class="mt-4">Bill Allocations</h4>
            <table class="data-table mt-2">
              <thead>
                <tr>
                  <th>Purchase Bill #</th>
                  <th>Supplier Invoice #</th>
                  <th>Allocated Amount</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let a of p.allocations">
                  <td class="font-mono">{{ a.billNumber || '—' }}</td>
                  <td>{{ a.supplierInvoiceNumber || '—' }}</td>
                  <td class="font-bold text-success">₹{{ a.allocatedAmount | number:'1.2-2' }}</td>
                </tr>
                <tr *ngIf="p.allocations.length === 0">
                  <td colspan="3" class="text-center text-muted">No specific bill allocations (Recorded as Advance Credit).</td>
                </tr>
              </tbody>
            </table>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeDetailsModal()">Close</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container { padding: 1.5rem; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem; }
    .page-title { font-size: 1.75rem; font-weight: 700; color: #f8fafc; margin: 0; }
    .page-subtitle { color: #94a3b8; font-size: 0.875rem; margin-top: 0.25rem; }
    .filter-toolbar { display: flex; justify-content: space-between; align-items: center; padding: 1rem; border-radius: 12px; margin-bottom: 1.5rem; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .filter-group { display: flex; gap: 1rem; align-items: center; }
    .filter-stats { display: flex; gap: 1rem; align-items: center; }
    .stat-highlight { font-weight: 600; color: #38bdf8; font-size: 0.95rem; }
    .table-card { border-radius: 12px; overflow: hidden; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .data-table { width: 100%; border-collapse: collapse; text-align: left; }
    .data-table th { background: rgba(15, 23, 42, 0.6); padding: 0.875rem 1rem; font-size: 0.75rem; text-transform: uppercase; letter-spacing: 0.05em; color: #94a3b8; border-bottom: 1px solid rgba(255, 255, 255, 0.08); }
    .data-table td { padding: 0.875rem 1rem; border-bottom: 1px solid rgba(255, 255, 255, 0.04); font-size: 0.875rem; color: #e2e8f0; }
    .data-table tr:hover { background: rgba(255, 255, 255, 0.02); }
    .row-reversed { opacity: 0.6; text-decoration: line-through; }
    .branch-tag, .method-tag { background: rgba(255, 255, 255, 0.06); padding: 0.2rem 0.5rem; border-radius: 6px; font-size: 0.75rem; }
    .text-amount { color: #f8fafc; }
    .text-success { color: #10b981; }
    .text-warning { color: #f59e0b; }
    .text-danger { color: #ef4444; }
    .badge { padding: 0.25rem 0.6rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; }
    .badge-success { background: rgba(16, 185, 129, 0.15); color: #10b981; }
    .badge-danger { background: rgba(239, 68, 68, 0.15); color: #ef4444; }
    .badge-info { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .action-buttons { display: flex; gap: 0.5rem; }
    .btn { padding: 0.5rem 1rem; border-radius: 8px; font-weight: 500; font-size: 0.875rem; cursor: pointer; border: none; transition: all 0.2s; }
    .btn-sm { padding: 0.25rem 0.6rem; font-size: 0.75rem; }
    .btn-primary { background: linear-gradient(135deg, #3b82f6, #2563eb); color: white; }
    .btn-secondary { background: rgba(255, 255, 255, 0.08); color: #cbd5e1; }
    .btn-danger { background: #ef4444; color: white; }
    .btn-ghost { background: transparent; color: #94a3b8; border: 1px solid rgba(255, 255, 255, 0.1); }
    .btn-ghost:hover { background: rgba(255, 255, 255, 0.05); color: #f8fafc; }
    .btn-danger-ghost { background: transparent; color: #ef4444; border: 1px solid rgba(239, 68, 68, 0.2); }
    .btn-danger-ghost:hover { background: rgba(239, 68, 68, 0.1); }
    .form-control { background: rgba(15, 23, 42, 0.6); border: 1px solid rgba(255, 255, 255, 0.1); color: white; padding: 0.5rem 0.75rem; border-radius: 8px; font-size: 0.875rem; width: 100%; }
    .form-control:focus { outline: none; border-color: #38bdf8; box-shadow: 0 0 0 2px rgba(56, 189, 248, 0.2); }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(0, 0, 0, 0.7); backdrop-filter: blur(4px); display: flex; align-items: center; justify-content: center; z-index: 1000; padding: 1rem; }
    .modal-card { background: #1e293b; border: 1px solid rgba(255, 255, 255, 0.1); border-radius: 16px; width: 100%; max-width: 550px; overflow: hidden; box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5); }
    .modal-lg { max-width: 800px; }
    .modal-header { display: flex; justify-content: space-between; align-items: center; padding: 1.25rem; border-bottom: 1px solid rgba(255, 255, 255, 0.08); }
    .modal-header h3 { margin: 0; font-size: 1.25rem; color: #f8fafc; }
    .btn-close { background: none; border: none; font-size: 1.5rem; color: #94a3b8; cursor: pointer; }
    .modal-body { padding: 1.25rem; max-height: 75vh; overflow-y: auto; }
    .modal-footer { display: flex; justify-content: flex-end; gap: 0.75rem; padding: 1.25rem; border-top: 1px solid rgba(255, 255, 255, 0.08); }
    .form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; }
    .full-width { grid-column: span 2; }
    .details-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; font-size: 0.9rem; }
    .empty-state-notice { background: rgba(255, 255, 255, 0.04); border-radius: 8px; padding: 1rem; text-align: center; color: #94a3b8; font-size: 0.875rem; }
    .alert { padding: 0.75rem 1rem; border-radius: 8px; font-size: 0.875rem; }
    .alert-danger { background: rgba(239, 68, 68, 0.15); border: 1px solid rgba(239, 68, 68, 0.3); color: #fca5a5; }
    .allocation-summary { display: flex; justify-content: flex-end; font-size: 0.875rem; }
    .ml-4 { margin-left: 1rem; }
  `]
})
export class SupplierPaymentsComponent implements OnInit {
  private readonly paymentService = inject(PaymentService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly procurementService = inject(ProcurementService);

  PaymentMethod = PaymentMethod;

  payments = signal<SupplierPayment[]>([]);
  suppliers = signal<Party[]>([]);
  branches = signal<Branch[]>([]);
  unpaidBills = signal<PurchaseBill[]>([]);

  supplierFilter = '';
  errorMessage = signal<string | null>(null);
  isSubmitting = signal<boolean>(false);

  // Modals
  showCreateModal = signal<boolean>(false);
  showReverseModal = signal<boolean>(false);
  showDetailsModal = signal<boolean>(false);
  selectedPayment = signal<SupplierPayment | null>(null);

  // Create Form State
  formBranchId = '';
  formSupplierId = '';
  formPaymentDate = new Date().toISOString().split('T')[0];
  formAmount = 0;
  formPaymentMethod = PaymentMethod.BankTransfer;
  formReferenceNumber = '';
  formNotes = '';
  billAllocations: Record<string, number> = {};

  // Reverse Form State
  reverseReason = '';

  ngOnInit(): void {
    this.loadSuppliers();
    this.loadBranches();
    this.loadPayments();
  }

  loadSuppliers(): void {
    this.masterDataService.getParties('Supplier').subscribe({
      next: res => { if (res.success && res.data) this.suppliers.set(res.data); }
    });
  }

  loadBranches(): void {
    this.masterDataService.getBranches().subscribe({
      next: res => { if (res.success && res.data) this.branches.set(res.data); }
    });
  }

  loadPayments(): void {
    this.paymentService.getSupplierPayments(this.supplierFilter || undefined).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.payments.set(res.data);
        }
      }
    });
  }

  totalDisbursed(): number {
    return this.payments().filter(p => !p.isReversed).reduce((sum, p) => sum + p.amount, 0);
  }

  openCreateModal(): void {
    this.formBranchId = this.branches()[0]?.id || '';
    this.formSupplierId = '';
    this.formPaymentDate = new Date().toISOString().split('T')[0];
    this.formAmount = 0;
    this.formPaymentMethod = PaymentMethod.BankTransfer;
    this.formReferenceNumber = '';
    this.formNotes = '';
    this.billAllocations = {};
    this.unpaidBills.set([]);
    this.errorMessage.set(null);
    this.showCreateModal.set(true);
  }

  closeCreateModal(): void {
    this.showCreateModal.set(false);
  }

  onSupplierChanged(): void {
    this.billAllocations = {};
    if (!this.formSupplierId) {
      this.unpaidBills.set([]);
      return;
    }

    this.procurementService.getBills(this.formSupplierId, undefined, 1, 100).subscribe({
      next: res => {
        if (res.success && res.data) {
          const openBills = res.data.filter((b: PurchaseBill) => b.supplierId === this.formSupplierId && b.balanceDue > 0);
          this.unpaidBills.set(openBills);
          this.autoAllocate();
        }
      }
    });
  }

  autoAllocate(): void {
    let remaining = this.formAmount;
    this.billAllocations = {};

    for (const bill of this.unpaidBills()) {
      if (remaining <= 0) break;
      const alloc = Math.min(bill.balanceDue, remaining);
      this.billAllocations[bill.id] = alloc;
      remaining -= alloc;
    }
  }

  validateAllocations(): void {
    // Keep amounts bounded
  }

  totalAllocated(): number {
    return Object.values(this.billAllocations).reduce((sum, val) => sum + (val || 0), 0);
  }

  unallocatedSurplus(): number {
    return Math.max(0, this.formAmount - this.totalAllocated());
  }

  submitPayment(): void {
    if (!this.formBranchId || !this.formSupplierId || this.formAmount <= 0) {
      this.errorMessage.set('Branch, Supplier, and positive Payment Amount are required.');
      return;
    }

    if (this.totalAllocated() > this.formAmount) {
      this.errorMessage.set('Total allocated amount cannot exceed the payment amount.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const allocations = Object.entries(this.billAllocations)
      .filter(([_, amt]) => amt > 0)
      .map(([billId, amt]) => ({ purchaseBillId: billId, allocatedAmount: amt }));

    const request: CreateSupplierPaymentRequest = {
      branchId: this.formBranchId,
      supplierId: this.formSupplierId,
      paymentDate: new Date(this.formPaymentDate).toISOString(),
      amount: this.formAmount,
      paymentMethod: this.formPaymentMethod,
      referenceNumber: this.formReferenceNumber || undefined,
      notes: this.formNotes || undefined,
      allocations: allocations.length > 0 ? allocations : undefined
    };

    this.paymentService.createSupplierPayment(request).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeCreateModal();
          this.loadPayments();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to record supplier payment.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error creating supplier payment.');
      }
    });
  }

  openReverseModal(payment: SupplierPayment): void {
    this.selectedPayment.set(payment);
    this.reverseReason = '';
    this.errorMessage.set(null);
    this.showReverseModal.set(true);
  }

  closeReverseModal(): void {
    this.showReverseModal.set(false);
    this.selectedPayment.set(null);
  }

  confirmReverse(): void {
    const payment = this.selectedPayment();
    if (!payment || !this.reverseReason.trim()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    this.paymentService.reverseSupplierPayment(payment.id, { reason: this.reverseReason }).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeReverseModal();
          this.loadPayments();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to reverse payment voucher.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error reversing payment voucher.');
      }
    });
  }

  viewDetails(payment: SupplierPayment): void {
    this.selectedPayment.set(payment);
    this.showDetailsModal.set(true);
  }

  closeDetailsModal(): void {
    this.showDetailsModal.set(false);
    this.selectedPayment.set(null);
  }
}
