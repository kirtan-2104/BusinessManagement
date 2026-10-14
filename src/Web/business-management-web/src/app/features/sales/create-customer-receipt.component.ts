import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ToastService } from '../../core/services/toast.service';
import {
  CreateCustomerReceiptRequest,
  CustomerReceiptAllocationRequest,
  SalesInvoice,
  PaymentMethod
} from '../../core/models/sales.models';
import { Party, Branch, PartyType } from '../../core/models/master-data.models';

interface InvoiceAllocationRow {
  invoiceId: string;
  invoiceNumber: string;
  invoiceDate: string;
  totalAmount: number;
  paidAmount: number;
  outstandingBalance: number;
  allocatedAmount: number;
}

@Component({
  selector: 'app-create-customer-receipt',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container">
      <!-- Breadcrumb & Top Bar -->
      <div class="page-header">
        <div class="header-left">
          <a routerLink="/sales/receipts" class="btn btn-secondary btn-sm back-link" id="link-back-receipts">
            <span>← Back to Receipts</span>
          </a>
          <div>
            <h1 class="page-title">Record Customer Receipt</h1>
            <p class="page-subtitle">Receive debtor settlement, match against open invoices, and allocate payments</p>
          </div>
        </div>
        <div class="header-actions">
          <button
            type="button"
            class="btn btn-primary"
            [disabled]="isSubmitting() || !isFormValid()"
            (click)="saveReceipt()"
            id="btn-submit-receipt"
          >
            {{ isSubmitting() ? 'Recording...' : 'Record Customer Receipt' }}
          </button>
        </div>
      </div>

      <!-- Main Form Grid -->
      <div class="receipt-form-grid">
        <!-- Receipt Header Card -->
        <div class="card glass-panel form-card">
          <h3 class="card-section-title">1. Receipt Header & Settlement Details</h3>

          <div class="form-row-3">
            <div class="form-group">
              <label for="rcpt-branch">Branch *</label>
              <select
                id="rcpt-branch"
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
              <label for="rcpt-customer">Customer (Debtor) *</label>
              <select
                id="rcpt-customer"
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
              <label for="rcpt-date">Receipt Date *</label>
              <input
                id="rcpt-date"
                type="date"
                class="form-control"
                [(ngModel)]="receiptDate"
              />
            </div>
          </div>

          <div class="form-row-3" style="margin-top: 14px;">
            <div class="form-group">
              <label for="rcpt-amount">Receipt Amount (₹) *</label>
              <input
                id="rcpt-amount"
                type="number"
                class="form-control highlight-input"
                [(ngModel)]="receiptAmount"
                min="0.01"
                step="0.01"
                placeholder="0.00"
              />
            </div>

            <div class="form-group">
              <label for="rcpt-method">Payment Method *</label>
              <select
                id="rcpt-method"
                class="form-control"
                [(ngModel)]="paymentMethod"
              >
                <option [ngValue]="1">Bank Transfer (NEFT/RTGS/IMPS)</option>
                <option [ngValue]="2">Cash</option>
                <option [ngValue]="3">Cheque</option>
                <option [ngValue]="4">UPI</option>
              </select>
            </div>

            <div class="form-group">
              <label for="rcpt-ref">Reference / Transaction Number</label>
              <input
                id="rcpt-ref"
                type="text"
                class="form-control"
                [(ngModel)]="referenceNumber"
                placeholder="UTR, Cheque #, UPI Ref ID..."
              />
            </div>
          </div>

          <div class="form-row-3" style="margin-top: 14px;">
            <div class="form-group" style="grid-column: 1 / -1;">
              <label for="rcpt-notes">Remarks / Narration</label>
              <input
                id="rcpt-notes"
                type="text"
                class="form-control"
                [(ngModel)]="notes"
                placeholder="Payment memo or account reconciliation notes..."
              />
            </div>
          </div>

          <!-- Customer Meta Box -->
          @if (selectedCustomer(); as cust) {
            <div class="customer-info-box">
              <div class="info-pill">
                <span class="info-label">GSTIN:</span>
                <span class="info-val">{{ cust.gstNumber || 'Unregistered' }}</span>
              </div>
              <div class="info-pill">
                <span class="info-label">Credit Limit:</span>
                <span class="info-val">₹{{ cust.creditLimit | number:'1.2-2' }}</span>
              </div>
              <div class="info-pill">
                <span class="info-label">City/State:</span>
                <span class="info-val">{{ cust.city || '—' }}, {{ cust.state || '—' }}</span>
              </div>
            </div>
          }
        </div>

        <!-- Open Invoices Allocation Card -->
        <div class="card glass-panel form-card">
          <div class="section-header-flex">
            <div>
              <h3 class="card-section-title" style="margin-bottom: 2px;">2. Open Invoices & Allocation</h3>
              <p class="section-desc">Allocate payment across open invoices or apply automatically via FIFO</p>
            </div>
            <div class="allocation-quick-actions">
              <button
                type="button"
                class="btn btn-secondary btn-sm"
                [disabled]="openInvoices.length === 0 || receiptAmount <= 0"
                (click)="autoAllocateFifo()"
                id="btn-auto-allocate"
              >
                ⚡ Auto-Allocate (FIFO)
              </button>
              <button
                type="button"
                class="btn btn-secondary btn-sm"
                [disabled]="openInvoices.length === 0"
                (click)="clearAllocations()"
              >
                Clear Allocations
              </button>
            </div>
          </div>

          @if (isLoadingInvoices()) {
            <div class="loading-state">Loading open invoices for selected customer...</div>
          } @else if (openInvoices.length === 0) {
            <div class="empty-state">
              <p>No unpaid posted invoices found for this customer.</p>
              <span class="empty-sub">Any receipt amount recorded will be logged as an unallocated advance receipt on the debtor account.</span>
            </div>
          } @else {
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Invoice No.</th>
                    <th>Invoice Date</th>
                    <th style="text-align: right;">Total Amount</th>
                    <th style="text-align: right;">Paid So Far</th>
                    <th style="text-align: right;">Outstanding Due</th>
                    <th style="width: 170px; text-align: right;">Allocate (₹)</th>
                    <th style="width: 80px;">Action</th>
                  </tr>
                </thead>
                <tbody>
                  @for (inv of openInvoices; track inv.invoiceId) {
                    <tr>
                      <td>
                        <strong>{{ inv.invoiceNumber }}</strong>
                      </td>
                      <td>{{ inv.invoiceDate | date:'mediumDate' }}</td>
                      <td class="num-cell">₹{{ inv.totalAmount | number:'1.2-2' }}</td>
                      <td class="num-cell">₹{{ inv.paidAmount | number:'1.2-2' }}</td>
                      <td class="num-cell">
                        <span class="due-pill">₹{{ inv.outstandingBalance | number:'1.2-2' }}</span>
                      </td>
                      <td>
                        <input
                          type="number"
                          class="form-control num-cell"
                          [(ngModel)]="inv.allocatedAmount"
                          min="0"
                          [max]="inv.outstandingBalance"
                          step="0.01"
                          placeholder="0.00"
                        />
                      </td>
                      <td>
                        <button
                          type="button"
                          class="btn-text-action"
                          (click)="allocateFull(inv)"
                          title="Allocate Full Remaining Due"
                        >
                          Max
                        </button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </div>

        <!-- Settlement Summary Card -->
        <div class="summary-wrapper">
          <div class="summary-card glass-panel">
            <h4 class="summary-title">Settlement Breakdown</h4>

            <div class="summary-row">
              <span class="summary-label">Total Receipt Amount:</span>
              <span class="summary-val receipt-total-val">₹{{ receiptAmount || 0 | number:'1.2-2' }}</span>
            </div>

            <div class="summary-row">
              <span class="summary-label">Total Allocated:</span>
              <span class="summary-val allocated-val">₹{{ totalAllocated() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-divider"></div>

            <div class="summary-row" [class.warn-unallocated]="unallocatedAmount() > 0">
              <span class="summary-label">Unallocated (Advance Balance):</span>
              <span class="summary-val">₹{{ unallocatedAmount() | number:'1.2-2' }}</span>
            </div>

            @if (totalAllocated() > receiptAmount) {
              <div class="alert alert-danger" style="margin-top: 8px; font-size: 0.8125rem;">
                ⚠️ Total allocated amount (₹{{ totalAllocated() | number:'1.2-2' }}) cannot exceed the receipt amount (₹{{ receiptAmount | number:'1.2-2' }}).
              </div>
            }

            <div class="summary-actions">
              <button
                type="button"
                class="btn btn-secondary w-full"
                routerLink="/sales/receipts"
              >
                Cancel
              </button>
              <button
                type="button"
                class="btn btn-primary w-full"
                [disabled]="isSubmitting() || !isFormValid()"
                (click)="saveReceipt()"
              >
                {{ isSubmitting() ? 'Recording Receipt...' : 'Record Customer Receipt' }}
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

    .receipt-form-grid {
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
      flex-wrap: wrap;
      gap: 12px;
    }

    .allocation-quick-actions {
      display: flex;
      gap: 8px;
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

    .highlight-input {
      font-size: 1.125rem;
      font-weight: 700;
      color: #34d399;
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

    .loading-state,
    .empty-state {
      padding: 32px 16px;
      text-align: center;
      color: var(--text-muted);
      font-size: 0.875rem;
    }

    .empty-sub {
      display: block;
      margin-top: 6px;
      font-size: 0.8125rem;
      color: var(--text-dim);
    }

    .table-responsive {
      overflow-x: auto;
    }

    .num-cell {
      text-align: right;
      font-family: monospace;
      font-size: 0.875rem;
    }

    .due-pill {
      color: #fbbf24;
      font-weight: 600;
    }

    .btn-text-action {
      background: rgba(99, 102, 241, 0.15);
      border: 1px solid rgba(99, 102, 241, 0.3);
      color: #a5b4fc;
      border-radius: 4px;
      padding: 4px 8px;
      font-size: 0.75rem;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.15s ease;
    }

    .btn-text-action:hover {
      background: rgba(99, 102, 241, 0.3);
      color: #ffffff;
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

    .receipt-total-val {
      font-size: 1.125rem;
      color: #34d399;
    }

    .allocated-val {
      color: #38bdf8;
    }

    .warn-unallocated {
      color: #fbbf24;
    }

    .summary-divider {
      height: 1px;
      background: var(--border-color);
      margin: 4px 0;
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
export class CreateCustomerReceiptComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly toastService = inject(ToastService);
  private readonly router = inject(Router);

  // Lookups
  readonly branches = signal<Branch[]>([]);
  readonly customers = signal<Party[]>([]);

  // State
  selectedBranchId: string = '';
  selectedCustomerId: string = '';
  receiptDate: string = new Date().toISOString().split('T')[0];
  receiptAmount: number = 0;
  paymentMethod: PaymentMethod = PaymentMethod.BankTransfer;
  referenceNumber: string = '';
  notes: string = '';

  openInvoices: InvoiceAllocationRow[] = [];
  isLoadingInvoices = signal<boolean>(false);
  isSubmitting = signal<boolean>(false);

  readonly selectedCustomer = computed(() => {
    return this.customers().find(c => c.id === this.selectedCustomerId);
  });

  readonly totalAllocated = computed(() => {
    return this.openInvoices.reduce((acc, it) => acc + (Number(it.allocatedAmount) || 0), 0);
  });

  readonly unallocatedAmount = computed(() => {
    const total = Number(this.receiptAmount) || 0;
    const allocated = this.totalAllocated();
    return Math.max(0, total - allocated);
  });

  ngOnInit(): void {
    this.loadBranches();
    this.loadCustomers();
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

  onCustomerChange(): void {
    if (!this.selectedCustomerId) {
      this.openInvoices = [];
      return;
    }

    this.isLoadingInvoices.set(true);
    this.salesService.getInvoices(this.selectedCustomerId).subscribe({
      next: res => {
        this.isLoadingInvoices.set(false);
        if (res.success && res.data) {
          // Filter for posted/partially paid with outstanding balance > 0
          this.openInvoices = res.data
            .filter(inv => inv.status !== 5 && inv.outstandingBalance > 0)
            .sort((a, b) => new Date(a.invoiceDate).getTime() - new Date(b.invoiceDate).getTime())
            .map(inv => ({
              invoiceId: inv.id,
              invoiceNumber: inv.invoiceNumber,
              invoiceDate: inv.invoiceDate,
              totalAmount: inv.totalAmount,
              paidAmount: inv.paidAmount,
              outstandingBalance: inv.outstandingBalance,
              allocatedAmount: 0
            }));
        }
      },
      error: () => {
        this.isLoadingInvoices.set(false);
      }
    });
  }

  autoAllocateFifo(): void {
    let remainingToAllocate = Number(this.receiptAmount) || 0;

    for (const inv of this.openInvoices) {
      if (remainingToAllocate <= 0) {
        inv.allocatedAmount = 0;
      } else {
        const canAllocate = Math.min(remainingToAllocate, inv.outstandingBalance);
        inv.allocatedAmount = Math.round(canAllocate * 100) / 100;
        remainingToAllocate = Math.round((remainingToAllocate - canAllocate) * 100) / 100;
      }
    }
  }

  clearAllocations(): void {
    for (const inv of this.openInvoices) {
      inv.allocatedAmount = 0;
    }
  }

  allocateFull(inv: InvoiceAllocationRow): void {
    const otherAllocated = this.openInvoices
      .filter(i => i.invoiceId !== inv.invoiceId)
      .reduce((acc, i) => acc + (Number(i.allocatedAmount) || 0), 0);

    const availableFromReceipt = Math.max(0, (Number(this.receiptAmount) || 0) - otherAllocated);
    const amount = Math.min(inv.outstandingBalance, availableFromReceipt);
    inv.allocatedAmount = Math.round(amount * 100) / 100;
  }

  isFormValid(): boolean {
    if (!this.selectedBranchId || !this.selectedCustomerId) return false;
    const amt = Number(this.receiptAmount);
    if (!amt || amt <= 0) return false;
    if (this.totalAllocated() > amt) return false;
    return true;
  }

  saveReceipt(): void {
    if (!this.isFormValid()) {
      this.toastService.showWarning('Please provide valid branch, customer, and a positive receipt amount.');
      return;
    }

    this.isSubmitting.set(true);

    const allocations: CustomerReceiptAllocationRequest[] = this.openInvoices
      .filter(inv => inv.allocatedAmount > 0)
      .map(inv => ({
        salesInvoiceId: inv.invoiceId,
        allocatedAmount: inv.allocatedAmount
      }));

    const req: CreateCustomerReceiptRequest = {
      branchId: this.selectedBranchId,
      customerId: this.selectedCustomerId,
      receiptDate: this.receiptDate,
      amount: Number(this.receiptAmount),
      paymentMethod: this.paymentMethod,
      currency: 'INR',
      referenceNumber: this.referenceNumber.trim() || undefined,
      notes: this.notes.trim() || undefined,
      allocations: allocations.length > 0 ? allocations : undefined
    };

    this.salesService.createReceipt(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success && res.data) {
          this.toastService.showSuccess(
            `Customer receipt ${res.data.receiptNumber} recorded successfully! (Allocated: ₹${res.data.allocatedAmount.toFixed(2)})`
          );
          this.router.navigate(['/sales/receipts']);
        }
      },
      error: () => {
        this.isSubmitting.set(false);
      }
    });
  }
}
