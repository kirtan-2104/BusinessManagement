import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import {
  CustomerReceipt,
  PaymentMethod,
  CreateCustomerReceiptRequest,
  CustomerReceiptAllocationRequest,
  SalesInvoice
} from '../../core/models/sales.models';
import { Party, Branch } from '../../core/models/master-data.models';

interface AllocationForm {
  salesInvoiceId: string;
  invoiceNumber: string;
  totalAmount: number;
  outstandingBalance: number;
  allocatedAmount: number;
  selected: boolean;
}

@Component({
  selector: 'app-customer-receipts',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Customer Receipts</h1>
          <p class="page-subtitle">Cash/Bank collections, invoice settlement allocations, and advance tracking</p>
        </div>
        <div class="header-actions">
          <a routerLink="/sales/receipts/new" class="btn btn-primary" id="btn-create-cr">
            <span>+ Record Customer Receipt</span>
          </a>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="customerFilter" (change)="loadReceipts()" id="select-customer-filter">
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
          <p>Loading receipts...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table">
          <thead>
            <tr>
              <th>Receipt #</th>
              <th>Date</th>
              <th>Customer</th>
              <th>Method</th>
              <th>Reference #</th>
              <th>Total Amount</th>
              <th>Allocated</th>
              <th>Unallocated (Advance)</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let r of receipts()">
              <td>
                <span class="font-mono text-bold">{{ r.receiptNumber }}</span>
              </td>
              <td>{{ r.receiptDate | date:'mediumDate' }}</td>
              <td>{{ r.customerName || 'N/A' }}</td>
              <td>
                <span class="badge badge-info">{{ r.paymentMethodName }}</span>
              </td>
              <td>{{ r.referenceNumber || '-' }}</td>
              <td>
                <strong style="color: var(--primary);">₹{{ r.amount | number:'1.2-2' }}</strong>
              </td>
              <td>₹{{ r.allocatedAmount | number:'1.2-2' }}</td>
              <td>
                <span *ngIf="r.unallocatedAmount > 0" class="badge badge-warning">
                  ₹{{ r.unallocatedAmount | number:'1.2-2' }} (Advance)
                </span>
                <span *ngIf="r.unallocatedAmount === 0" class="text-dim">₹0.00</span>
              </td>
              <td>
                <span *ngIf="r.isReversed" class="badge badge-danger">REVERSED</span>
                <span *ngIf="!r.isReversed" class="badge badge-success">ACTIVE</span>
              </td>
              <td>
                <div class="action-buttons">
                  <button class="btn-icon" (click)="viewDetails(r)" title="View Details">👁️</button>
                  <button *ngIf="!r.isReversed" class="btn btn-sm btn-danger" (click)="reverseReceipt(r)" title="Reverse Receipt">
                    Reverse
                  </button>
                </div>
              </td>
            </tr>
            <tr *ngIf="receipts().length === 0">
              <td colspan="10" class="empty-state">No customer receipts found.</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Create Receipt Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Record Customer Receipt</h3>
            <button class="close-btn" (click)="closeModal()">×</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newReceipt.branchId">
                  <option *ngFor="let b of branches()" [ngValue]="b.id">{{ b.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Customer *</label>
                <select class="form-control" [(ngModel)]="newReceipt.customerId" (change)="onCustomerChanged()">
                  <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Receipt Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newReceipt.receiptDate" />
              </div>

              <div class="form-group">
                <label>Payment Method *</label>
                <select class="form-control" [(ngModel)]="newReceipt.paymentMethod">
                  <option [ngValue]="1">Bank Transfer (NEFT/RTGS/IMPS)</option>
                  <option [ngValue]="2">Cash</option>
                  <option [ngValue]="3">Cheque</option>
                  <option [ngValue]="4">UPI</option>
                </select>
              </div>

              <div class="form-group">
                <label>Amount (₹) *</label>
                <input type="number" class="form-control" [(ngModel)]="newReceipt.amount" (input)="recalculateAllocations()" min="0.01" step="0.01" />
              </div>

              <div class="form-group">
                <label>Reference # (Cheque/UTR/UPI Txn)</label>
                <input type="text" class="form-control" [(ngModel)]="newReceipt.referenceNumber" placeholder="e.g. UTR12345678" />
              </div>

              <div class="form-group">
                <label>Notes</label>
                <input type="text" class="form-control" [(ngModel)]="newReceipt.notes" placeholder="Receipt remarks..." />
              </div>
            </div>

            <!-- Invoice Allocation Matrix -->
            <div class="line-items-section" style="margin-top: 24px;">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px;">
                <h4 style="margin: 0;">Outstanding Invoices Settlement Allocation</h4>
                <div>
                  <button class="btn btn-sm btn-ghost" (click)="autoAllocate()" [disabled]="outstandingInvoices.length === 0">
                    Auto-Allocate FIFO
                  </button>
                </div>
              </div>

              <table class="data-table compact-table">
                <thead>
                  <tr>
                    <th style="width: 40px;">Select</th>
                    <th>Invoice #</th>
                    <th>Total Amount</th>
                    <th>Outstanding Balance</th>
                    <th style="width: 140px;">Allocated Amount (₹)</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let inv of outstandingInvoices">
                    <td>
                      <input type="checkbox" [(ngModel)]="inv.selected" (change)="onInvoiceSelectionChanged(inv)" />
                    </td>
                    <td><span class="font-mono">{{ inv.invoiceNumber }}</span></td>
                    <td>₹{{ inv.totalAmount | number:'1.2-2' }}</td>
                    <td><strong style="color: var(--danger);">₹{{ inv.outstandingBalance | number:'1.2-2' }}</strong></td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="inv.allocatedAmount" (input)="recalculateAllocations()" [disabled]="!inv.selected" min="0" [max]="inv.outstandingBalance" step="0.01" />
                    </td>
                  </tr>
                  <tr *ngIf="outstandingInvoices.length === 0">
                    <td colspan="5" class="empty-state">No unpaid invoices found for this customer. Any receipt amount will be treated as customer advance.</td>
                  </tr>
                </tbody>
              </table>

              <!-- Allocation Summary -->
              <div class="totals-summary" style="margin-top: 16px; display: flex; justify-content: flex-end;">
                <div class="glass-panel" style="padding: 12px 24px; min-width: 320px; text-align: right;">
                  <div>Total Receipt: <strong>₹{{ newReceipt.amount | number:'1.2-2' }}</strong></div>
                  <div>Allocated to Invoices: <strong style="color: var(--success);">₹{{ totalAllocated | number:'1.2-2' }}</strong></div>
                  <div style="font-size: 16px; margin-top: 8px; border-top: 1px solid var(--border-color); padding-top: 8px;">
                    Unallocated (Customer Advance): <strong [style.color]="unallocatedAdvance > 0 ? 'var(--warning)' : 'var(--text-main)'">₹{{ unallocatedAdvance | number:'1.2-2' }}</strong>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-ghost" (click)="closeModal()" [disabled]="isSaving">Cancel</button>
            <button class="btn btn-primary" (click)="saveReceipt()" [disabled]="isSaving" id="btn-save-cr">
              {{ isSaving ? 'Saving...' : 'Record Receipt' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedReceipt" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Receipt Details - {{ selectedReceipt.receiptNumber }}</h3>
            <button class="close-btn" (click)="selectedReceipt = null">×</button>
          </div>

          <div class="modal-body">
            <div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; margin-bottom: 20px;">
              <div><strong>Customer:</strong> {{ selectedReceipt.customerName }}</div>
              <div><strong>Branch:</strong> {{ selectedReceipt.branchName }}</div>
              <div><strong>Receipt Date:</strong> {{ selectedReceipt.receiptDate | date:'mediumDate' }}</div>
              <div><strong>Method:</strong> {{ selectedReceipt.paymentMethodName }}</div>
              <div><strong>Total Amount:</strong> <strong style="color: var(--primary);">₹{{ selectedReceipt.amount | number:'1.2-2' }}</strong></div>
              <div><strong>Allocated:</strong> ₹{{ selectedReceipt.allocatedAmount | number:'1.2-2' }}</div>
              <div><strong>Advance:</strong> ₹{{ selectedReceipt.unallocatedAmount | number:'1.2-2' }}</div>
              <div>
                <strong>Status:</strong>
                <span *ngIf="selectedReceipt.isReversed" class="badge badge-danger">REVERSED</span>
                <span *ngIf="!selectedReceipt.isReversed" class="badge badge-success">ACTIVE</span>
              </div>
            </div>

            <div *ngIf="selectedReceipt.isReversed" class="alert alert-danger" style="margin-bottom: 16px;">
              <strong>Reversal Reason:</strong> {{ selectedReceipt.reversalReason }} (by {{ selectedReceipt.reversedBy }} at {{ selectedReceipt.reversedAt | date:'short' }})
            </div>

            <h4>Invoice Allocations</h4>
            <table class="data-table compact-table">
              <thead>
                <tr>
                  <th>Invoice Number</th>
                  <th>Settled Amount</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let a of selectedReceipt.allocations">
                  <td><span class="font-mono">{{ a.invoiceNumber }}</span></td>
                  <td><strong>₹{{ a.allocatedAmount | number:'1.2-2' }}</strong></td>
                </tr>
                <tr *ngIf="selectedReceipt.allocations.length === 0">
                  <td colspan="2" class="empty-state">No invoice allocations (Entire amount treated as Customer Advance).</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="selectedReceipt = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class ReceiptsComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);

  readonly receipts = signal<CustomerReceipt[]>([]);
  readonly customers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  customerFilter: string | null = null;
  isModalOpen = signal(false);
  isSaving = false;
  selectedReceipt: CustomerReceipt | null = null;

  newReceipt: any = {
    branchId: '',
    customerId: '',
    receiptDate: new Date().toISOString().substring(0, 10),
    paymentMethod: 1,
    amount: 10000,
    referenceNumber: '',
    notes: ''
  };

  outstandingInvoices: AllocationForm[] = [];
  totalAllocated = 0;
  unallocatedAdvance = 0;

  ngOnInit(): void {
    this.loadDropdowns();
    this.loadReceipts();
  }

  loadReceipts(): void {
    this.isLoading.set(true);
    this.salesService.getReceipts(this.customerFilter || undefined).subscribe({
      next: res => {
        this.receipts.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load customer receipts');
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
  }

  onCustomerChanged(): void {
    if (!this.newReceipt.customerId) {
      this.outstandingInvoices = [];
      this.recalculateAllocations();
      return;
    }

    this.salesService.getInvoices(this.newReceipt.customerId).subscribe(res => {
      const unpaid = (res.data || [])
        .filter(i => (i.status === 2 || i.status === 3) && i.outstandingBalance > 0);

      this.outstandingInvoices = unpaid.map(i => ({
        salesInvoiceId: i.id,
        invoiceNumber: i.invoiceNumber,
        totalAmount: i.totalAmount,
        outstandingBalance: i.outstandingBalance,
        allocatedAmount: 0,
        selected: false
      }));

      this.recalculateAllocations();
    });
  }

  openCreateModal(): void {
    const bId = this.branches().length > 0 ? this.branches()[0].id : '';
    const cId = this.customers().length > 0 ? this.customers()[0].id : '';
    this.newReceipt = {
      branchId: bId,
      customerId: cId,
      receiptDate: new Date().toISOString().substring(0, 10),
      paymentMethod: 1,
      amount: 10000,
      referenceNumber: '',
      notes: ''
    };
    this.onCustomerChanged();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  onInvoiceSelectionChanged(inv: AllocationForm): void {
    if (inv.selected) {
      const remainingToAllocate = Math.max(0, (this.newReceipt.amount || 0) - this.totalAllocated);
      inv.allocatedAmount = Math.min(inv.outstandingBalance, remainingToAllocate);
    } else {
      inv.allocatedAmount = 0;
    }
    this.recalculateAllocations();
  }

  autoAllocate(): void {
    let remaining = this.newReceipt.amount || 0;
    for (const inv of this.outstandingInvoices) {
      if (remaining <= 0) {
        inv.selected = false;
        inv.allocatedAmount = 0;
      } else {
        const canTake = Math.min(inv.outstandingBalance, remaining);
        inv.selected = true;
        inv.allocatedAmount = canTake;
        remaining -= canTake;
      }
    }
    this.recalculateAllocations();
  }

  recalculateAllocations(): void {
    let sum = 0;
    for (const inv of this.outstandingInvoices) {
      if (inv.selected) {
        sum += (inv.allocatedAmount || 0);
      }
    }
    this.totalAllocated = sum;
    this.unallocatedAdvance = Math.max(0, (this.newReceipt.amount || 0) - sum);
  }

  saveReceipt(): void {
    if (!this.newReceipt.branchId || !this.newReceipt.customerId || !this.newReceipt.amount || this.newReceipt.amount <= 0) {
      this.errorMessage.set('Please select branch, customer, and enter a valid positive amount.');
      return;
    }

    if (this.totalAllocated > this.newReceipt.amount) {
      this.errorMessage.set('Total allocated amount cannot exceed receipt amount.');
      return;
    }

    const allocations: CustomerReceiptAllocationRequest[] = this.outstandingInvoices
      .filter(i => i.selected && i.allocatedAmount > 0)
      .map(i => ({
        salesInvoiceId: i.salesInvoiceId,
        allocatedAmount: i.allocatedAmount
      }));

    this.isSaving = true;
    const req: CreateCustomerReceiptRequest = {
      branchId: this.newReceipt.branchId,
      customerId: this.newReceipt.customerId,
      receiptDate: new Date(this.newReceipt.receiptDate).toISOString(),
      amount: this.newReceipt.amount,
      paymentMethod: this.newReceipt.paymentMethod,
      currency: 'INR',
      referenceNumber: this.newReceipt.referenceNumber,
      notes: this.newReceipt.notes,
      allocations: allocations.length > 0 ? allocations : undefined
    };

    this.salesService.createReceipt(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Customer receipt recorded successfully.');
        this.loadReceipts();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to record receipt');
      }
    });
  }

  reverseReceipt(r: CustomerReceipt): void {
    const reason = prompt(`Enter reason for reversing receipt ${r.receiptNumber}:`);
    if (!reason) return;

    this.salesService.reverseReceipt(r.id, reason).subscribe({
      next: () => {
        this.successMessage.set(`Receipt ${r.receiptNumber} reversed and invoices restored.`);
        this.loadReceipts();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Reversal failed')
    });
  }

  viewDetails(r: CustomerReceipt): void {
    this.selectedReceipt = r;
  }
}
