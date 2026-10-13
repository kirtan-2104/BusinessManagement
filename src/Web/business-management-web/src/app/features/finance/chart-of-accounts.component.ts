import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService } from '../../core/services/finance.service';
import {
  Account,
  AccountClassification,
  AccountCategory,
  CreateAccountRequest,
  UpdateAccountRequest
} from '../../core/models/finance.models';

@Component({
  selector: 'app-chart-of-accounts',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Chart of Accounts (CoA)</h1>
          <p class="page-subtitle">Hierarchical general ledger account architecture, control accounts, and financial classifications</p>
        </div>
        <div class="header-actions">
          <button *ngIf="accounts().length === 0" class="btn btn-secondary mr-2" (click)="seedStandard()" id="btn-seed-coa">
            ⚡ Seed Standard CoA
          </button>
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-account">
            + New Account
          </button>
        </div>
      </div>

      <!-- KPI Summary Cards -->
      <div class="analytics-grid">
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Accounts</div>
          <div class="kpi-value">{{ accounts().length }}</div>
          <div class="kpi-sub">In Current Tenant Chart</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Active Ledger Heads</div>
          <div class="kpi-value text-success">{{ activeCount() }}</div>
          <div class="kpi-sub">Ready for Journal Posting</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Protected Control Accounts</div>
          <div class="kpi-value text-primary">{{ systemCount() }}</div>
          <div class="kpi-sub">Reconciliation & Sub-ledger Anchors (BR-FIN-04)</div>
        </div>
      </div>

      <!-- Filters & Classification Tabs -->
      <div class="glass-panel filter-toolbar">
        <div class="tab-group">
          <button
            class="tab-btn"
            [class.active]="selectedClassification === null"
            (click)="setClassification(null)">
            All Accounts
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedClassification === 1"
            (click)="setClassification(1)">
            Assets (1xxx)
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedClassification === 2"
            (click)="setClassification(2)">
            Liabilities (2xxx)
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedClassification === 3"
            (click)="setClassification(3)">
            Equity (3xxx)
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedClassification === 4"
            (click)="setClassification(4)">
            Revenue (4xxx)
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedClassification === 5"
            (click)="setClassification(5)">
            Expenses (5xxx/6xxx)
          </button>
        </div>

        <div class="filter-group">
          <input
            type="text"
            class="form-control"
            placeholder="Search code or name..."
            [(ngModel)]="searchQuery"
            id="input-search-accounts" />
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger mb-4">
        {{ errorMessage() }}
      </div>
      <div *ngIf="successMessage()" class="alert alert-success mb-4">
        {{ successMessage() }}
      </div>

      <!-- Accounts Table -->
      <div class="glass-panel table-card">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading Chart of Accounts...</p>
        </div>

        <div *ngIf="!isLoading() && filteredAccounts().length === 0" class="empty-state">
          <div class="empty-icon">🏛️</div>
          <h3>No accounts found</h3>
          <p>No ledger accounts matched your criteria or Chart of Accounts is empty.</p>
          <button *ngIf="accounts().length === 0" class="btn btn-primary mt-3" (click)="seedStandard()">
            Seed Standard Accounts
          </button>
        </div>

        <div *ngIf="!isLoading() && filteredAccounts().length > 0" class="table-responsive">
          <table class="data-table">
            <thead>
              <tr>
                <th>Code</th>
                <th>Account Name</th>
                <th>Classification</th>
                <th>Category</th>
                <th>Currency</th>
                <th>Flags</th>
                <th>Status</th>
                <th style="text-align: right;">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let a of filteredAccounts()">
                <td>
                  <span class="code-badge font-mono">{{ a.code }}</span>
                </td>
                <td>
                  <div class="font-bold text-main">{{ a.name }}</div>
                  <div *ngIf="a.description" class="text-xs text-muted">{{ a.description }}</div>
                  <div *ngIf="a.parentAccountName" class="text-xs text-dim">
                    ↳ Parent: {{ a.parentAccountCode }} - {{ a.parentAccountName }}
                  </div>
                </td>
                <td>
                  <span [ngClass]="getClassificationBadge(a.classification)">
                    {{ getClassificationName(a.classification) }}
                  </span>
                </td>
                <td>
                  <span class="category-tag">{{ getCategoryName(a.category) }}</span>
                </td>
                <td>{{ a.currency }}</td>
                <td>
                  <span *ngIf="a.isSystemAccount" class="badge badge-system" title="System Control Account - Protected from Deletion">
                    System
                  </span>
                  <span *ngIf="a.isReconciliationAccount" class="badge badge-reconcile" title="Reconciliation Control Account">
                    Control
                  </span>
                </td>
                <td>
                  <span class="badge" [class.badge-active]="a.isActive" [class.badge-inactive]="!a.isActive">
                    {{ a.isActive ? 'Active' : 'Inactive' }}
                  </span>
                </td>
                <td style="text-align: right;">
                  <button class="btn btn-sm btn-outline mr-2" (click)="openEditModal(a)">
                    Edit
                  </button>
                  <button
                    *ngIf="!a.isSystemAccount"
                    class="btn btn-sm"
                    [class.btn-danger]="a.isActive"
                    [class.btn-secondary]="!a.isActive"
                    (click)="toggleActive(a)">
                    {{ a.isActive ? 'Deactivate' : 'Activate' }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Create / Edit Modal -->
      <div *ngIf="showModal()" class="modal-backdrop">
        <div class="glass-panel modal-content">
          <div class="modal-header">
            <h2>{{ isEditing ? 'Edit Account' : 'Create New Account' }}</h2>
            <button class="btn-close" (click)="closeModal()">×</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group" *ngIf="!isEditing">
                <label class="form-label">Account Code *</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formCode"
                  placeholder="e.g. 1010 or 6010"
                  id="input-account-code" />
                <span class="form-hint">Unique numerical identifier in chart hierarchy</span>
              </div>
              <div class="form-group">
                <label class="form-label">Account Name *</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formName"
                  placeholder="e.g. ICICI Corporate Bank Account"
                  id="input-account-name" />
              </div>
            </div>

            <div class="form-grid mt-3">
              <div class="form-group" *ngIf="!isEditing">
                <label class="form-label">Classification *</label>
                <select class="form-control" [(ngModel)]="formClassification" id="select-account-classification">
                  <option [ngValue]="1">Asset (1xxx)</option>
                  <option [ngValue]="2">Liability (2xxx)</option>
                  <option [ngValue]="3">Equity (3xxx)</option>
                  <option [ngValue]="4">Revenue (4xxx)</option>
                  <option [ngValue]="5">Expense (5xxx/6xxx)</option>
                </select>
              </div>
              <div class="form-group">
                <label class="form-label">Category *</label>
                <select class="form-control" [(ngModel)]="formCategory" id="select-account-category">
                  <option [ngValue]="1">Bank and Cash</option>
                  <option [ngValue]="2">Accounts Receivable</option>
                  <option [ngValue]="3">Inventory</option>
                  <option [ngValue]="4">Current Asset</option>
                  <option [ngValue]="5">Fixed Asset</option>
                  <option [ngValue]="6">Accounts Payable</option>
                  <option [ngValue]="7">Current Liability</option>
                  <option [ngValue]="8">Long-Term Liability</option>
                  <option [ngValue]="9">Equity Capital</option>
                  <option [ngValue]="10">Retained Earnings</option>
                  <option [ngValue]="11">Operating Revenue</option>
                  <option [ngValue]="12">Other Income</option>
                  <option [ngValue]="13">Cost of Goods Sold</option>
                  <option [ngValue]="14">Operating Expense</option>
                  <option [ngValue]="15">Tax Expense</option>
                </select>
              </div>
            </div>

            <div class="form-grid mt-3">
              <div class="form-group">
                <label class="form-label">Parent Account (Optional)</label>
                <select class="form-control" [(ngModel)]="formParentId" id="select-parent-account">
                  <option [ngValue]="null">-- None (Root Account) --</option>
                  <option *ngFor="let parent of availableParents()" [ngValue]="parent.id">
                    {{ parent.code }} - {{ parent.name }}
                  </option>
                </select>
              </div>
              <div class="form-group" *ngIf="!isEditing">
                <label class="form-label">Currency</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formCurrency"
                  placeholder="INR"
                  id="input-account-currency" />
              </div>
            </div>

            <div class="form-group mt-3">
              <label class="form-label">Description / Remarks</label>
              <textarea
                class="form-control"
                rows="2"
                [(ngModel)]="formDescription"
                placeholder="Specific instructions or account ledger purpose..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeModal()">Cancel</button>
            <button
              class="btn btn-primary"
              [disabled]="isSubmitting()"
              (click)="submitAccount()"
              id="btn-save-account">
              {{ isSubmitting() ? 'Saving...' : 'Save Account' }}
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      padding: 32px;
      max-width: 1400px;
      margin: 0 auto;
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 24px;
    }
    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0 0 6px 0;
    }
    .page-subtitle {
      font-size: 0.9375rem;
      color: var(--text-muted);
      margin: 0;
    }
    .analytics-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
      gap: 16px;
      margin-bottom: 24px;
    }
    .kpi-card {
      padding: 20px;
      border-radius: var(--radius-lg);
    }
    .kpi-label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--text-muted);
      text-transform: uppercase;
      letter-spacing: 0.05em;
      margin-bottom: 8px;
    }
    .kpi-value {
      font-size: 2rem;
      font-weight: 800;
      color: var(--text-main);
      line-height: 1.2;
    }
    .kpi-sub {
      font-size: 0.8125rem;
      color: var(--text-dim);
      margin-top: 6px;
    }
    .filter-toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 12px 20px;
      margin-bottom: 24px;
      border-radius: var(--radius-lg);
      flex-wrap: wrap;
      gap: 16px;
    }
    .tab-group {
      display: flex;
      gap: 6px;
      flex-wrap: wrap;
    }
    .tab-btn {
      padding: 8px 14px;
      border-radius: var(--radius-md);
      font-size: 0.8125rem;
      font-weight: 600;
      background: rgba(255, 255, 255, 0.04);
      border: 1px solid var(--border-color);
      color: var(--text-muted);
      cursor: pointer;
      transition: var(--transition);
    }
    .tab-btn:hover {
      background: rgba(255, 255, 255, 0.08);
      color: var(--text-main);
    }
    .tab-btn.active {
      background: var(--primary);
      border-color: var(--primary);
      color: #ffffff;
    }
    .code-badge {
      padding: 4px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.08);
      font-weight: 700;
      letter-spacing: 0.05em;
    }
    .font-mono {
      font-family: monospace;
    }
    .category-tag {
      font-size: 0.75rem;
      padding: 3px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.05);
      color: var(--text-muted);
    }
    .badge {
      padding: 4px 8px;
      border-radius: 4px;
      font-size: 0.6875rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }
    .badge-system {
      background: rgba(14, 165, 233, 0.15);
      color: #38bdf8;
      border: 1px solid rgba(14, 165, 233, 0.3);
      margin-right: 4px;
    }
    .badge-reconcile {
      background: rgba(245, 158, 11, 0.15);
      color: #fbbf24;
      border: 1px solid rgba(245, 158, 11, 0.3);
    }
    .badge-active {
      background: rgba(16, 185, 129, 0.15);
      color: #34d399;
      border: 1px solid rgba(16, 185, 129, 0.3);
    }
    .badge-inactive {
      background: rgba(239, 68, 68, 0.15);
      color: #f87171;
      border: 1px solid rgba(239, 68, 68, 0.3);
    }
    .cls-asset {
      color: #38bdf8;
      font-weight: 600;
    }
    .cls-liability {
      color: #fbbf24;
      font-weight: 600;
    }
    .cls-equity {
      color: #a78bfa;
      font-weight: 600;
    }
    .cls-revenue {
      color: #34d399;
      font-weight: 600;
    }
    .cls-expense {
      color: #f87171;
      font-weight: 600;
    }
    .table-card {
      border-radius: var(--radius-lg);
      overflow: hidden;
    }
    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
    }
    .data-table th {
      padding: 14px 18px;
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-dim);
      border-bottom: 1px solid var(--border-color);
      background: rgba(255, 255, 255, 0.02);
    }
    .data-table td {
      padding: 14px 18px;
      font-size: 0.875rem;
      border-bottom: 1px solid rgba(255, 255, 255, 0.04);
      color: var(--text-main);
    }
    .data-table tr:hover td {
      background: rgba(255, 255, 255, 0.03);
    }
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.7);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 16px;
    }
    .modal-content {
      width: 100%;
      max-width: 620px;
      border-radius: var(--radius-lg);
      padding: 28px;
    }
    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 20px;
    }
    .modal-header h2 {
      font-size: 1.25rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0;
    }
    .btn-close {
      background: transparent;
      border: none;
      font-size: 1.5rem;
      color: var(--text-dim);
      cursor: pointer;
    }
    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      margin-top: 24px;
    }
    .form-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 16px;
    }
    .form-group {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }
    .form-label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--text-muted);
    }
    .form-hint {
      font-size: 0.75rem;
      color: var(--text-dim);
    }
    .loading-state, .empty-state {
      padding: 60px 20px;
      text-align: center;
    }
    .empty-icon {
      font-size: 3rem;
      margin-bottom: 12px;
    }
    .mr-2 { margin-right: 8px; }
    .mt-3 { margin-top: 12px; }
    .mb-4 { margin-bottom: 16px; }
  `]
})
export class ChartOfAccountsComponent implements OnInit {
  private readonly financeService = inject(FinanceService);

  readonly accounts = signal<Account[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly showModal = signal<boolean>(false);

  selectedClassification: number | null = null;
  searchQuery = '';
  isEditing = false;
  editingId: string | null = null;

  // Form Fields
  formCode = '';
  formName = '';
  formDescription = '';
  formClassification: number = 1;
  formCategory: number = 1;
  formParentId: string | null = null;
  formCurrency = 'INR';

  ngOnInit(): void {
    this.loadAccounts();
  }

  loadAccounts(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.financeService.getAccounts().subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.accounts.set(res.data);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to load Chart of Accounts.');
      }
    });
  }

  seedStandard(): void {
    this.isLoading.set(true);
    this.financeService.seedStandardAccounts().subscribe({
      next: res => {
        if (res.success) {
          this.successMessage.set('Standard Chart of Accounts successfully seeded!');
          this.loadAccounts();
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to seed accounts.');
      }
    });
  }

  setClassification(cls: number | null): void {
    this.selectedClassification = cls;
  }

  filteredAccounts(): Account[] {
    let list = this.accounts();
    if (this.selectedClassification !== null) {
      list = list.filter(a => a.classification === this.selectedClassification);
    }
    if (this.searchQuery.trim()) {
      const q = this.searchQuery.toLowerCase().trim();
      list = list.filter(a => a.code.toLowerCase().includes(q) || a.name.toLowerCase().includes(q));
    }
    return list;
  }

  availableParents(): Account[] {
    if (this.isEditing && this.editingId) {
      return this.accounts().filter(a => a.id !== this.editingId);
    }
    return this.accounts();
  }

  activeCount(): number {
    return this.accounts().filter(a => a.isActive).length;
  }

  systemCount(): number {
    return this.accounts().filter(a => a.isSystemAccount).length;
  }

  openCreateModal(): void {
    this.isEditing = false;
    this.editingId = null;
    this.formCode = '';
    this.formName = '';
    this.formDescription = '';
    this.formClassification = 1;
    this.formCategory = 1;
    this.formParentId = null;
    this.formCurrency = 'INR';
    this.errorMessage.set(null);
    this.showModal.set(true);
  }

  openEditModal(a: Account): void {
    this.isEditing = true;
    this.editingId = a.id;
    this.formCode = a.code;
    this.formName = a.name;
    this.formDescription = a.description || '';
    this.formClassification = a.classification;
    this.formCategory = a.category;
    this.formParentId = a.parentAccountId || null;
    this.formCurrency = a.currency;
    this.errorMessage.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  submitAccount(): void {
    if (!this.formName.trim() || (!this.isEditing && !this.formCode.trim())) {
      this.errorMessage.set('Account Code and Name are required.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    if (this.isEditing && this.editingId) {
      const req: UpdateAccountRequest = {
        name: this.formName,
        description: this.formDescription || undefined,
        category: this.formCategory,
        parentAccountId: this.formParentId || undefined
      };

      this.financeService.updateAccount(this.editingId, req).subscribe({
        next: res => {
          this.isSubmitting.set(false);
          if (res.success) {
            this.closeModal();
            this.loadAccounts();
            this.successMessage.set(`Account '${this.formName}' updated.`);
          } else {
            this.errorMessage.set(res.errors?.[0]?.message || 'Failed to update account.');
          }
        },
        error: err => {
          this.isSubmitting.set(false);
          this.errorMessage.set(err.error?.message || 'Server error updating account.');
        }
      });
    } else {
      const req: CreateAccountRequest = {
        code: this.formCode,
        name: this.formName,
        description: this.formDescription || undefined,
        classification: this.formClassification,
        category: this.formCategory,
        parentAccountId: this.formParentId || undefined,
        currency: this.formCurrency
      };

      this.financeService.createAccount(req).subscribe({
        next: res => {
          this.isSubmitting.set(false);
          if (res.success) {
            this.closeModal();
            this.loadAccounts();
            this.successMessage.set(`Account '${this.formCode}' created successfully.`);
          } else {
            this.errorMessage.set(res.errors?.[0]?.message || 'Failed to create account.');
          }
        },
        error: err => {
          this.isSubmitting.set(false);
          this.errorMessage.set(err.error?.message || 'Server error creating account.');
        }
      });
    }
  }

  toggleActive(a: Account): void {
    const action$ = a.isActive
      ? this.financeService.deactivateAccount(a.id)
      : this.financeService.activateAccount(a.id);

    action$.subscribe({
      next: res => {
        if (res.success) {
          this.loadAccounts();
        }
      },
      error: err => {
        this.errorMessage.set(err.error?.message || 'Failed to change account status.');
      }
    });
  }

  getClassificationName(cls: AccountClassification): string {
    switch (cls) {
      case 1: return 'Asset';
      case 2: return 'Liability';
      case 3: return 'Equity';
      case 4: return 'Revenue';
      case 5: return 'Expense';
      default: return 'Unknown';
    }
  }

  getClassificationBadge(cls: AccountClassification): string {
    switch (cls) {
      case 1: return 'cls-asset';
      case 2: return 'cls-liability';
      case 3: return 'cls-equity';
      case 4: return 'cls-revenue';
      case 5: return 'cls-expense';
      default: return '';
    }
  }

  getCategoryName(cat: AccountCategory): string {
    switch (cat) {
      case 1: return 'Bank & Cash';
      case 2: return 'Accounts Receivable';
      case 3: return 'Inventory';
      case 4: return 'Current Asset';
      case 5: return 'Fixed Asset';
      case 6: return 'Accounts Payable';
      case 7: return 'Current Liability';
      case 8: return 'Long-Term Liability';
      case 9: return 'Equity Capital';
      case 10: return 'Retained Earnings';
      case 11: return 'Operating Revenue';
      case 12: return 'Other Income';
      case 13: return 'Cost of Goods Sold';
      case 14: return 'Operating Expense';
      case 15: return 'Tax Expense';
      default: return 'Other';
    }
  }
}
