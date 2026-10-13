import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PaymentService } from '../../core/services/payment.service';
import { MasterDataService } from '../../core/services/master-data.service';
import {
  ExpenseEntry,
  ExpenseCategory,
  ExpenseStatus,
  PaymentMethod,
  CreateExpenseRequest,
  CreateExpenseCategoryRequest,
  ExpenseAnalytics
} from '../../core/models/payment.models';
import { Branch } from '../../core/models/master-data.models';

@Component({
  selector: 'app-expenses',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Corporate Expense Management</h1>
          <p class="page-subtitle">Disbursements, operational overhead, approval workflows, and tax compliance</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-secondary mr-2" (click)="openCreateCategoryModal()" id="btn-create-category">
            + Expense Head
          </button>
          <button class="btn btn-primary" (click)="openCreateExpenseModal()" id="btn-create-expense">
            + Record Expense Voucher
          </button>
        </div>
      </div>

      <!-- Analytics Cards -->
      <div class="analytics-grid">
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Period Expenses</div>
          <div class="kpi-value text-danger">₹{{ analytics()?.totalExpense | number:'1.2-2' }}</div>
          <div class="kpi-sub">{{ analytics()?.voucherCount || 0 }} Active Vouchers</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Tax / GST Paid</div>
          <div class="kpi-value text-primary">₹{{ analytics()?.totalTax | number:'1.2-2' }}</div>
          <div class="kpi-sub">Eligible Input Tax on operational purchases</div>
        </div>
        <div class="glass-panel category-pill-card">
          <div class="kpi-label mb-2">Category Breakdown</div>
          <div class="breakdown-tags">
            <span *ngFor="let cat of analytics()?.categories" class="cat-pill">
              {{ cat.expenseCategoryName }}: <strong>₹{{ cat.totalAmount | number:'1.2-2' }}</strong> ({{ cat.percentage }}%)
            </span>
            <span *ngIf="!analytics()?.categories?.length" class="text-sm text-muted">No expenses recorded in this period.</span>
          </div>
        </div>
      </div>

      <!-- Filters Toolbar -->
      <div class="glass-panel filter-toolbar mt-4">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="categoryFilter" (change)="loadExpenses()" id="filter-category">
            <option value="">All Categories</option>
            <option *ngFor="let c of categories()" [value]="c.id">{{ c.name }} ({{ c.code }})</option>
          </select>
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadExpenses()" id="filter-status">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="ExpenseStatus.Draft">Draft</option>
            <option [ngValue]="ExpenseStatus.Approved">Approved</option>
            <option [ngValue]="ExpenseStatus.Paid">Paid</option>
            <option [ngValue]="ExpenseStatus.Cancelled">Cancelled</option>
          </select>
        </div>
        <div class="filter-stats">
          <span class="badge badge-info">{{ expenses().length }} Vouchers Shown</span>
        </div>
      </div>

      <!-- Expense Vouchers Table -->
      <div class="glass-panel table-card mt-3">
        <div class="table-responsive">
          <table class="data-table" id="table-expenses">
            <thead>
              <tr>
                <th>Voucher #</th>
                <th>Date</th>
                <th>Category</th>
                <th>Paid To</th>
                <th>Branch</th>
                <th>Method</th>
                <th>Amount</th>
                <th>Tax</th>
                <th>Total (₹)</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let e of expenses()" [class.row-cancelled]="e.status === ExpenseStatus.Cancelled">
                <td class="font-mono font-bold">{{ e.expenseNumber }}</td>
                <td>{{ e.expenseDate | date:'mediumDate' }}</td>
                <td><span class="cat-tag">{{ e.expenseCategoryName }}</span></td>
                <td class="font-medium">{{ e.paidTo || '—' }}</td>
                <td><span class="branch-tag">{{ e.branchName || 'Main' }}</span></td>
                <td><span class="method-tag">{{ e.paymentMethodName }}</span></td>
                <td>₹{{ e.amount | number:'1.2-2' }}</td>
                <td class="text-muted">₹{{ e.taxAmount | number:'1.2-2' }}</td>
                <td class="font-bold text-amount">₹{{ e.totalAmount | number:'1.2-2' }}</td>
                <td>
                  <span class="badge" [ngClass]="getStatusBadge(e.status)">
                    {{ e.statusName }}
                  </span>
                </td>
                <td>
                  <div class="action-buttons">
                    <button *ngIf="e.status === ExpenseStatus.Draft" class="btn btn-sm btn-success-ghost" (click)="approveExpense(e)" title="Approve Voucher">
                      Approve
                    </button>
                    <button *ngIf="e.status !== ExpenseStatus.Cancelled" class="btn btn-sm btn-danger-ghost" (click)="openCancelModal(e)" title="Cancel Voucher">
                      Cancel
                    </button>
                    <button class="btn btn-sm btn-ghost" (click)="viewDetails(e)" title="View Details">
                      Details
                    </button>
                  </div>
                </td>
              </tr>
              <tr *ngIf="expenses().length === 0">
                <td colspan="11" class="text-center py-5 text-muted">
                  No expense vouchers found matching the filter criteria.
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Record Expense Voucher Modal -->
      <div class="modal-backdrop" *ngIf="showCreateExpenseModal()">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <h3>Record Corporate Expense Voucher</h3>
            <button class="btn-close" (click)="closeCreateExpenseModal()">&times;</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="formBranchId" id="input-exp-branch">
                  <option value="">Select Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }}</option>
                </select>
              </div>
              <div class="form-group">
                <label>Expense Head / Category *</label>
                <select class="form-control" [(ngModel)]="formCategoryId" id="input-exp-cat">
                  <option value="">Select Category</option>
                  <option *ngFor="let c of categories()" [value]="c.id">{{ c.name }} ({{ c.code }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Expense Date *</label>
                <input type="date" class="form-control" [(ngModel)]="formExpenseDate" id="input-exp-date" />
              </div>
              <div class="form-group">
                <label>Paid To (Payee / Vendor)</label>
                <input type="text" class="form-control" [(ngModel)]="formPaidTo" placeholder="e.g. Landlord, Utility Board" id="input-exp-payee" />
              </div>
              <div class="form-group">
                <label>Base Amount (₹) *</label>
                <input type="number" class="form-control" [(ngModel)]="formAmount" min="0.01" step="0.01" id="input-exp-amount" />
              </div>
              <div class="form-group">
                <label>Tax / GST Amount (₹)</label>
                <input type="number" class="form-control" [(ngModel)]="formTaxAmount" min="0" step="0.01" id="input-exp-tax" />
              </div>
              <div class="form-group">
                <label>Payment Method *</label>
                <select class="form-control" [(ngModel)]="formPaymentMethod" id="input-exp-method">
                  <option [ngValue]="PaymentMethod.BankTransfer">Bank Transfer</option>
                  <option [ngValue]="PaymentMethod.Cash">Cash</option>
                  <option [ngValue]="PaymentMethod.UPI">UPI</option>
                  <option [ngValue]="PaymentMethod.Cheque">Cheque</option>
                  <option [ngValue]="PaymentMethod.Card">Card</option>
                </select>
              </div>
              <div class="form-group">
                <label>Reference # (Bill / Receipt / Txn ID)</label>
                <input type="text" class="form-control" [(ngModel)]="formReferenceNumber" placeholder="e.g. BILL-9921" id="input-exp-ref" />
              </div>
              <div class="form-group full-width">
                <label>Description / Business Purpose</label>
                <textarea class="form-control" [(ngModel)]="formDescription" rows="2" placeholder="Details of expense purpose..."></textarea>
              </div>
            </div>

            <div class="total-callout mt-3">
              <span>Total Payable Amount:</span>
              <strong class="total-number">₹{{ (formAmount + formTaxAmount) | number:'1.2-2' }}</strong>
            </div>

            <div class="alert alert-danger mt-3" *ngIf="errorMessage()">
              {{ errorMessage() }}
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateExpenseModal()">Cancel</button>
            <button class="btn btn-primary" (click)="submitExpense()" [disabled]="isSubmitting() || formAmount <= 0" id="btn-submit-expense">
              {{ isSubmitting() ? 'Saving...' : 'Save Expense Voucher' }}
            </button>
          </div>
        </div>
      </div>

      <!-- Create Category Modal -->
      <div class="modal-backdrop" *ngIf="showCreateCategoryModal()">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Add New Expense Head / Category</h3>
            <button class="btn-close" (click)="closeCreateCategoryModal()">&times;</button>
          </div>
          <div class="modal-body">
            <div class="form-group">
              <label>Category Name *</label>
              <input type="text" class="form-control" [(ngModel)]="catName" placeholder="e.g. Legal & Professional Fees" id="input-cat-name" />
            </div>
            <div class="form-group mt-3">
              <label>Category Code *</label>
              <input type="text" class="form-control font-mono" [(ngModel)]="catCode" placeholder="e.g. EXP-LEGAL" id="input-cat-code" />
            </div>
            <div class="form-group mt-3">
              <label>Description</label>
              <textarea class="form-control" [(ngModel)]="catDesc" rows="2" placeholder="Optional description..."></textarea>
            </div>
            <div class="alert alert-danger mt-2" *ngIf="errorMessage()">
              {{ errorMessage() }}
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateCategoryModal()">Cancel</button>
            <button class="btn btn-primary" (click)="submitCategory()" [disabled]="isSubmitting() || !catName.trim() || !catCode.trim()" id="btn-submit-cat">
              {{ isSubmitting() ? 'Saving...' : 'Create Category' }}
            </button>
          </div>
        </div>
      </div>

      <!-- Cancel Expense Modal -->
      <div class="modal-backdrop" *ngIf="showCancelModal()">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Cancel Expense Voucher: {{ selectedExpense()?.expenseNumber }}</h3>
            <button class="btn-close" (click)="closeCancelModal()">&times;</button>
          </div>
          <div class="modal-body">
            <p>Are you sure you want to cancel voucher <strong>{{ selectedExpense()?.expenseNumber }}</strong> for ₹{{ selectedExpense()?.totalAmount | number:'1.2-2' }}?</p>
            <div class="form-group mt-3">
              <label>Cancellation Reason *</label>
              <textarea class="form-control" [(ngModel)]="cancelReason" rows="3" placeholder="Provide reason for cancellation..."></textarea>
            </div>
            <div class="alert alert-danger mt-2" *ngIf="errorMessage()">
              {{ errorMessage() }}
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCancelModal()">Cancel</button>
            <button class="btn btn-danger" (click)="confirmCancel()" [disabled]="isSubmitting() || !cancelReason.trim()" id="btn-confirm-cancel-exp">
              {{ isSubmitting() ? 'Cancelling...' : 'Confirm Cancellation' }}
            </button>
          </div>
        </div>
      </div>

      <!-- Details Modal -->
      <div class="modal-backdrop" *ngIf="showDetailsModal()">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <h3>Voucher Details: {{ selectedExpense()?.expenseNumber }}</h3>
            <button class="btn-close" (click)="closeDetailsModal()">&times;</button>
          </div>
          <div class="modal-body" *ngIf="selectedExpense() as e">
            <div class="details-grid">
              <div><span class="text-muted">Head:</span> <strong>{{ e.expenseCategoryName }} ({{ e.expenseCategoryCode }})</strong></div>
              <div><span class="text-muted">Date:</span> <strong>{{ e.expenseDate | date:'mediumDate' }}</strong></div>
              <div><span class="text-muted">Payee:</span> <strong>{{ e.paidTo || 'N/A' }}</strong></div>
              <div><span class="text-muted">Branch:</span> <strong>{{ e.branchName || 'Main' }}</strong></div>
              <div><span class="text-muted">Base Amount:</span> <strong>₹{{ e.amount | number:'1.2-2' }}</strong></div>
              <div><span class="text-muted">Tax Amount:</span> <strong>₹{{ e.taxAmount | number:'1.2-2' }}</strong></div>
              <div><span class="text-muted">Total Paid:</span> <strong class="text-amount font-bold">₹{{ e.totalAmount | number:'1.2-2' }}</strong></div>
              <div><span class="text-muted">Method:</span> <strong>{{ e.paymentMethodName }}</strong></div>
              <div><span class="text-muted">Reference:</span> {{ e.referenceNumber || 'None' }}</div>
              <div><span class="text-muted">Created:</span> {{ e.createdAt | date:'short' }} by {{ e.createdBy }}</div>
            </div>

            <div class="alert alert-success mt-3" *ngIf="e.approvedAt">
              Approved on {{ e.approvedAt | date:'medium' }} by {{ e.approvedBy }}.
            </div>

            <div class="alert alert-danger mt-3" *ngIf="e.status === ExpenseStatus.Cancelled">
              Cancelled on {{ e.cancelledAt | date:'medium' }} by {{ e.cancelledBy }}.<br />
              <em>Reason: {{ e.cancellationReason }}</em>
            </div>

            <div class="mt-3" *ngIf="e.description">
              <span class="text-muted">Purpose / Remarks:</span>
              <p class="mt-1 text-sm">{{ e.description }}</p>
            </div>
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
    .analytics-grid { display: grid; grid-template-columns: 280px 280px 1fr; gap: 1rem; }
    .kpi-card { padding: 1.25rem; border-radius: 12px; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .category-pill-card { padding: 1.25rem; border-radius: 12px; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .kpi-label { font-size: 0.8rem; text-transform: uppercase; letter-spacing: 0.05em; color: #94a3b8; }
    .kpi-value { font-size: 1.85rem; font-weight: 700; margin: 0.35rem 0; color: #f8fafc; }
    .kpi-sub { font-size: 0.8rem; color: #64748b; }
    .breakdown-tags { display: flex; flex-wrap: wrap; gap: 0.5rem; }
    .cat-pill { background: rgba(255, 255, 255, 0.05); padding: 0.3rem 0.6rem; border-radius: 6px; font-size: 0.8rem; color: #e2e8f0; }
    .filter-toolbar { display: flex; justify-content: space-between; align-items: center; padding: 1rem; border-radius: 12px; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .filter-group { display: flex; gap: 1rem; align-items: center; }
    .table-card { border-radius: 12px; overflow: hidden; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .data-table { width: 100%; border-collapse: collapse; text-align: left; }
    .data-table th { background: rgba(15, 23, 42, 0.6); padding: 0.875rem 1rem; font-size: 0.75rem; text-transform: uppercase; letter-spacing: 0.05em; color: #94a3b8; border-bottom: 1px solid rgba(255, 255, 255, 0.08); }
    .data-table td { padding: 0.875rem 1rem; border-bottom: 1px solid rgba(255, 255, 255, 0.04); font-size: 0.875rem; color: #e2e8f0; }
    .data-table tr:hover { background: rgba(255, 255, 255, 0.02); }
    .row-cancelled { opacity: 0.5; text-decoration: line-through; }
    .cat-tag, .branch-tag, .method-tag { background: rgba(255, 255, 255, 0.06); padding: 0.2rem 0.5rem; border-radius: 6px; font-size: 0.75rem; }
    .badge { padding: 0.25rem 0.6rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; }
    .badge-draft { background: rgba(148, 163, 184, 0.15); color: #cbd5e1; }
    .badge-approved { background: rgba(16, 185, 129, 0.15); color: #10b981; }
    .badge-paid { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .badge-cancelled { background: rgba(239, 68, 68, 0.15); color: #ef4444; }
    .badge-info { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .action-buttons { display: flex; gap: 0.5rem; }
    .btn { padding: 0.5rem 1rem; border-radius: 8px; font-weight: 500; font-size: 0.875rem; cursor: pointer; border: none; transition: all 0.2s; }
    .btn-sm { padding: 0.25rem 0.6rem; font-size: 0.75rem; }
    .btn-primary { background: linear-gradient(135deg, #3b82f6, #2563eb); color: white; }
    .btn-secondary { background: rgba(255, 255, 255, 0.08); color: #cbd5e1; }
    .btn-danger { background: #ef4444; color: white; }
    .btn-ghost { background: transparent; color: #94a3b8; border: 1px solid rgba(255, 255, 255, 0.1); }
    .btn-success-ghost { background: transparent; color: #10b981; border: 1px solid rgba(16, 185, 129, 0.3); }
    .btn-danger-ghost { background: transparent; color: #ef4444; border: 1px solid rgba(239, 68, 68, 0.3); }
    .form-control { background: rgba(15, 23, 42, 0.6); border: 1px solid rgba(255, 255, 255, 0.1); color: white; padding: 0.5rem 0.75rem; border-radius: 8px; font-size: 0.875rem; width: 100%; }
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
    .total-callout { background: rgba(255, 255, 255, 0.04); padding: 0.75rem 1rem; border-radius: 8px; display: flex; justify-content: space-between; align-items: center; font-size: 1rem; }
    .total-number { font-size: 1.25rem; color: #38bdf8; }
    .alert { padding: 0.75rem 1rem; border-radius: 8px; font-size: 0.875rem; }
    .alert-danger { background: rgba(239, 68, 68, 0.15); border: 1px solid rgba(239, 68, 68, 0.3); color: #fca5a5; }
    .alert-success { background: rgba(16, 185, 129, 0.15); border: 1px solid rgba(16, 185, 129, 0.3); color: #6ee7b7; }
    .mr-2 { margin-right: 0.5rem; }
  `]
})
export class ExpensesComponent implements OnInit {
  private readonly paymentService = inject(PaymentService);
  private readonly masterDataService = inject(MasterDataService);

  ExpenseStatus = ExpenseStatus;
  PaymentMethod = PaymentMethod;

  expenses = signal<ExpenseEntry[]>([]);
  categories = signal<ExpenseCategory[]>([]);
  branches = signal<Branch[]>([]);
  analytics = signal<ExpenseAnalytics | null>(null);

  categoryFilter = '';
  statusFilter: ExpenseStatus | null = null;
  errorMessage = signal<string | null>(null);
  isSubmitting = signal<boolean>(false);

  // Modals
  showCreateExpenseModal = signal<boolean>(false);
  showCreateCategoryModal = signal<boolean>(false);
  showCancelModal = signal<boolean>(false);
  showDetailsModal = signal<boolean>(false);
  selectedExpense = signal<ExpenseEntry | null>(null);

  // Form State
  formBranchId = '';
  formCategoryId = '';
  formExpenseDate = new Date().toISOString().split('T')[0];
  formPaidTo = '';
  formAmount = 0;
  formTaxAmount = 0;
  formPaymentMethod = PaymentMethod.BankTransfer;
  formReferenceNumber = '';
  formDescription = '';

  // Category Form State
  catName = '';
  catCode = '';
  catDesc = '';

  // Cancel Form State
  cancelReason = '';

  ngOnInit(): void {
    this.loadBranches();
    this.loadCategories();
    this.loadExpenses();
    this.loadAnalytics();
  }

  loadBranches(): void {
    this.masterDataService.getBranches().subscribe({
      next: res => { if (res.success && res.data) this.branches.set(res.data); }
    });
  }

  loadCategories(): void {
    this.paymentService.getExpenseCategories().subscribe({
      next: res => { if (res.success && res.data) this.categories.set(res.data); }
    });
  }

  loadExpenses(): void {
    this.paymentService.getExpenses({
      categoryId: this.categoryFilter || undefined,
      status: this.statusFilter || undefined
    }).subscribe({
      next: res => { if (res.success && res.data) this.expenses.set(res.data); }
    });
  }

  loadAnalytics(): void {
    this.paymentService.getExpenseAnalytics().subscribe({
      next: res => { if (res.success && res.data) this.analytics.set(res.data); }
    });
  }

  openCreateExpenseModal(): void {
    this.formBranchId = this.branches()[0]?.id || '';
    this.formCategoryId = this.categories()[0]?.id || '';
    this.formExpenseDate = new Date().toISOString().split('T')[0];
    this.formPaidTo = '';
    this.formAmount = 0;
    this.formTaxAmount = 0;
    this.formPaymentMethod = PaymentMethod.BankTransfer;
    this.formReferenceNumber = '';
    this.formDescription = '';
    this.errorMessage.set(null);
    this.showCreateExpenseModal.set(true);
  }

  closeCreateExpenseModal(): void {
    this.showCreateExpenseModal.set(false);
  }

  submitExpense(): void {
    if (!this.formBranchId || !this.formCategoryId || this.formAmount <= 0) {
      this.errorMessage.set('Branch, Category, and positive Base Amount are required.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const request: CreateExpenseRequest = {
      branchId: this.formBranchId,
      expenseCategoryId: this.formCategoryId,
      expenseDate: new Date(this.formExpenseDate).toISOString(),
      amount: this.formAmount,
      taxAmount: this.formTaxAmount || 0,
      paymentMethod: this.formPaymentMethod,
      paidTo: this.formPaidTo || undefined,
      referenceNumber: this.formReferenceNumber || undefined,
      description: this.formDescription || undefined
    };

    this.paymentService.createExpense(request).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeCreateExpenseModal();
          this.loadExpenses();
          this.loadAnalytics();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to save expense voucher.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error creating expense voucher.');
      }
    });
  }

  openCreateCategoryModal(): void {
    this.catName = '';
    this.catCode = '';
    this.catDesc = '';
    this.errorMessage.set(null);
    this.showCreateCategoryModal.set(true);
  }

  closeCreateCategoryModal(): void {
    this.showCreateCategoryModal.set(false);
  }

  submitCategory(): void {
    if (!this.catName.trim() || !this.catCode.trim()) {
      this.errorMessage.set('Category Name and Code are required.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const request: CreateExpenseCategoryRequest = {
      name: this.catName,
      code: this.catCode,
      description: this.catDesc || undefined
    };

    this.paymentService.createExpenseCategory(request).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeCreateCategoryModal();
          this.loadCategories();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to create category.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error creating category.');
      }
    });
  }

  approveExpense(e: ExpenseEntry): void {
    this.paymentService.approveExpense(e.id).subscribe({
      next: res => {
        if (res.success) {
          this.loadExpenses();
          this.loadAnalytics();
        }
      }
    });
  }

  openCancelModal(e: ExpenseEntry): void {
    this.selectedExpense.set(e);
    this.cancelReason = '';
    this.errorMessage.set(null);
    this.showCancelModal.set(true);
  }

  closeCancelModal(): void {
    this.showCancelModal.set(false);
    this.selectedExpense.set(null);
  }

  confirmCancel(): void {
    const e = this.selectedExpense();
    if (!e || !this.cancelReason.trim()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    this.paymentService.cancelExpense(e.id, this.cancelReason).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeCancelModal();
          this.loadExpenses();
          this.loadAnalytics();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to cancel expense.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error cancelling expense.');
      }
    });
  }

  viewDetails(e: ExpenseEntry): void {
    this.selectedExpense.set(e);
    this.showDetailsModal.set(true);
  }

  closeDetailsModal(): void {
    this.showDetailsModal.set(false);
    this.selectedExpense.set(null);
  }

  getStatusBadge(status: ExpenseStatus): string {
    switch (status) {
      case ExpenseStatus.Draft: return 'badge-draft';
      case ExpenseStatus.Approved: return 'badge-approved';
      case ExpenseStatus.Paid: return 'badge-paid';
      case ExpenseStatus.Cancelled: return 'badge-cancelled';
      default: return 'badge-draft';
    }
  }
}
