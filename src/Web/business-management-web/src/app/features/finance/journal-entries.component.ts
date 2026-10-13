import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService } from '../../core/services/finance.service';
import { MasterDataService } from '../../core/services/master-data.service';
import {
  JournalEntry,
  JournalEntryStatus,
  JournalSourceType,
  CreateJournalEntryRequest,
  CreateJournalEntryLineRequest,
  Account,
  ReverseJournalRequest
} from '../../core/models/finance.models';
import { Branch } from '../../core/models/master-data.models';

interface JournalLineForm {
  accountId: string;
  debit: number;
  credit: number;
  description: string;
}

@Component({
  selector: 'app-journal-entries',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">General Ledger Journal Entries</h1>
          <p class="page-subtitle">Double-entry accounting vouchers, balanced postings (BR-FIN-01), and immutable reversal offsets (BR-FIN-02)</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-journal">
            + New Journal Voucher
          </button>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadJournals()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="0">Draft</option>
            <option [ngValue]="1">Posted</option>
            <option [ngValue]="2">Reversed</option>
          </select>
          <select class="form-control" [(ngModel)]="sourceFilter" (change)="loadJournals()" id="select-source-filter">
            <option [ngValue]="null">All Source Types</option>
            <option [ngValue]="0">Manual Journal</option>
            <option [ngValue]="1">Sales Invoice</option>
            <option [ngValue]="2">Purchase Bill</option>
            <option [ngValue]="3">Customer Receipt</option>
            <option [ngValue]="4">Supplier Payment</option>
            <option [ngValue]="5">Corporate Expense</option>
          </select>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger mb-4">
        {{ errorMessage() }}
      </div>
      <div *ngIf="successMessage()" class="alert alert-success mb-4">
        {{ successMessage() }}
      </div>

      <!-- Journals Table -->
      <div class="glass-panel table-card">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading journal entries...</p>
        </div>

        <div *ngIf="!isLoading() && journals().length === 0" class="empty-state">
          <div class="empty-icon">📖</div>
          <h3>No journal entries found</h3>
          <p>Create a manual journal voucher or perform transactions to post entries.</p>
        </div>

        <div *ngIf="!isLoading() && journals().length > 0" class="table-responsive">
          <table class="data-table">
            <thead>
              <tr>
                <th>Entry #</th>
                <th>Date</th>
                <th>Narration</th>
                <th>Source</th>
                <th>Total Amount</th>
                <th>Status</th>
                <th style="text-align: right;">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let j of journals()">
                <td>
                  <span class="font-mono font-bold">{{ j.entryNumber }}</span>
                </td>
                <td>{{ j.date | date:'dd MMM yyyy' }}</td>
                <td>
                  <div class="font-bold text-main">{{ j.narration }}</div>
                  <div *ngIf="j.sourceDocumentNumber" class="text-xs text-dim">
                    Doc: {{ j.sourceDocumentNumber }}
                  </div>
                  <div *ngIf="j.isReversed" class="text-xs text-danger font-semibold">
                    Reversed: {{ j.reversalReason }}
                  </div>
                </td>
                <td>
                  <span class="source-tag">{{ getSourceName(j.sourceType) }}</span>
                </td>
                <td>
                  <span class="font-mono font-bold">₹{{ j.totalAmount | number:'1.2-2' }}</span>
                </td>
                <td>
                  <span [ngClass]="getStatusBadge(j.status)">
                    {{ getStatusName(j.status) }}
                  </span>
                </td>
                <td style="text-align: right;">
                  <button class="btn btn-sm btn-outline mr-2" (click)="viewDetails(j)">
                    View
                  </button>
                  <button
                    *ngIf="j.status === 0"
                    class="btn btn-sm btn-primary mr-2"
                    (click)="postJournal(j)">
                    Post
                  </button>
                  <button
                    *ngIf="j.status === 1 && !j.isReversed"
                    class="btn btn-sm btn-danger"
                    (click)="openReverseModal(j)">
                    Reverse
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- New Journal Voucher Modal -->
      <div *ngIf="showCreateModal()" class="modal-backdrop">
        <div class="glass-panel modal-content modal-wide">
          <div class="modal-header">
            <h2>Compose General Ledger Journal Voucher</h2>
            <button class="btn-close" (click)="closeCreateModal()">×</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label class="form-label">Branch *</label>
                <select class="form-control" [(ngModel)]="formBranchId" id="select-journal-branch">
                  <option value="">Select Operating Branch</option>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }} ({{ b.code }})</option>
                </select>
              </div>
              <div class="form-group">
                <label class="form-label">Posting Date *</label>
                <input type="date" class="form-control" [(ngModel)]="formDate" id="input-journal-date" />
              </div>
            </div>

            <div class="form-group mt-3">
              <label class="form-label">Voucher Narration *</label>
              <input
                type="text"
                class="form-control"
                [(ngModel)]="formNarration"
                placeholder="Business justification / ledger explanation..."
                id="input-journal-narration" />
            </div>

            <!-- Dynamic Lines Table -->
            <div class="lines-section mt-4">
              <div class="lines-header">
                <h3>Voucher Debit & Credit Lines (Double-Entry)</h3>
                <button class="btn btn-sm btn-secondary" (click)="addLine()">+ Add Line</button>
              </div>

              <div class="table-responsive mt-2">
                <table class="data-table line-items-table">
                  <thead>
                    <tr>
                      <th style="width: 35%;">Account Head *</th>
                      <th style="width: 25%;">Line Memo / Description</th>
                      <th style="width: 18%;">Debit (₹)</th>
                      <th style="width: 18%;">Credit (₹)</th>
                      <th style="width: 4%;"></th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr *ngFor="let line of formLines; let i = index">
                      <td>
                        <select class="form-control form-control-sm" [(ngModel)]="line.accountId">
                          <option value="">Select Account</option>
                          <option *ngFor="let acc of accounts()" [value]="acc.id">
                            {{ acc.code }} - {{ acc.name }}
                          </option>
                        </select>
                      </td>
                      <td>
                        <input
                          type="text"
                          class="form-control form-control-sm"
                          placeholder="Optional memo..."
                          [(ngModel)]="line.description" />
                      </td>
                      <td>
                        <input
                          type="number"
                          step="0.01"
                          class="form-control form-control-sm font-mono"
                          [(ngModel)]="line.debit"
                          (ngModelChange)="onDebitChange(line)" />
                      </td>
                      <td>
                        <input
                          type="number"
                          step="0.01"
                          class="form-control form-control-sm font-mono"
                          [(ngModel)]="line.credit"
                          (ngModelChange)="onCreditChange(line)" />
                      </td>
                      <td style="text-align: center;">
                        <button class="btn-remove" (click)="removeLine(i)" title="Remove line">×</button>
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>

              <!-- Live Double-Entry Balancing Card -->
              <div class="balance-card mt-3">
                <div class="balance-col">
                  <span class="text-xs text-muted">TOTAL DEBITS</span>
                  <span class="balance-val font-mono">₹{{ totalDebits() | number:'1.2-2' }}</span>
                </div>
                <div class="balance-col">
                  <span class="text-xs text-muted">TOTAL CREDITS</span>
                  <span class="balance-val font-mono">₹{{ totalCredits() | number:'1.2-2' }}</span>
                </div>
                <div class="balance-col">
                  <span class="text-xs text-muted">IMBALANCE / DIFFERENCE</span>
                  <span class="balance-val font-mono" [class.text-danger]="!isBalanced()" [class.text-success]="isBalanced()">
                    ₹{{ balanceDifference() | number:'1.2-2' }}
                  </span>
                </div>
                <div class="balance-status">
                  <span *ngIf="isBalanced() && totalDebits() > 0" class="badge badge-success">
                    ✓ Balanced Entry
                  </span>
                  <span *ngIf="!isBalanced() || totalDebits() === 0" class="badge badge-warning">
                    ⚠ Unbalanced (Must equal 0)
                  </span>
                </div>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateModal()">Cancel</button>
            <button
              class="btn btn-primary"
              [disabled]="isSubmitting() || !isBalanced() || totalDebits() <= 0"
              (click)="submitJournal()"
              id="btn-post-journal">
              {{ isSubmitting() ? 'Posting Voucher...' : 'Post Journal Voucher' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedJournal()" class="modal-backdrop">
        <div class="glass-panel modal-content modal-wide">
          <div class="modal-header">
            <h2>Journal Voucher: {{ selectedJournal()?.entryNumber }}</h2>
            <button class="btn-close" (click)="closeDetailsModal()">×</button>
          </div>
          <div class="modal-body">
            <div class="details-grid">
              <div><strong>Date:</strong> {{ selectedJournal()?.date | date:'dd MMM yyyy' }}</div>
              <div><strong>Posting Date:</strong> {{ selectedJournal()?.postingDate ? (selectedJournal()?.postingDate | date:'dd MMM yyyy') : 'Not Posted' }}</div>
              <div><strong>Status:</strong> {{ getStatusName(selectedJournal()?.status!) }}</div>
              <div><strong>Source:</strong> {{ getSourceName(selectedJournal()?.sourceType!) }}</div>
              <div *ngIf="selectedJournal()?.sourceDocumentNumber">
                <strong>Source Document:</strong> {{ selectedJournal()?.sourceDocumentNumber }}
              </div>
              <div><strong>Total Amount:</strong> ₹{{ selectedJournal()?.totalAmount | number:'1.2-2' }}</div>
            </div>

            <div class="mt-3">
              <strong>Narration:</strong> {{ selectedJournal()?.narration }}
            </div>

            <div *ngIf="selectedJournal()?.isReversed" class="alert alert-danger mt-3">
              <strong>Reversed:</strong> {{ selectedJournal()?.reversalReason }} by {{ selectedJournal()?.reversedBy }} at {{ selectedJournal()?.reversedAt | date:'medium' }}
            </div>

            <div class="table-responsive mt-4">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Account Code</th>
                    <th>Account Name</th>
                    <th>Memo</th>
                    <th style="text-align: right;">Debit (₹)</th>
                    <th style="text-align: right;">Credit (₹)</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let l of selectedJournal()?.lines">
                    <td class="font-mono">{{ l.accountCode }}</td>
                    <td class="font-bold">{{ l.accountName }}</td>
                    <td>{{ l.description || '-' }}</td>
                    <td style="text-align: right;" class="font-mono">
                      {{ l.debit > 0 ? ('₹' + (l.debit | number:'1.2-2')) : '-' }}
                    </td>
                    <td style="text-align: right;" class="font-mono">
                      {{ l.credit > 0 ? ('₹' + (l.credit | number:'1.2-2')) : '-' }}
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeDetailsModal()">Close</button>
          </div>
        </div>
      </div>

      <!-- Reversal Modal -->
      <div *ngIf="showReverseModal()" class="modal-backdrop">
        <div class="glass-panel modal-content">
          <div class="modal-header">
            <h2>Reverse Journal Voucher</h2>
            <button class="btn-close" (click)="closeReverseModal()">×</button>
          </div>
          <div class="modal-body">
            <p>
              Reversing voucher <strong>{{ reversingJournal()?.entryNumber }}</strong> will generate an immutable offsetting journal entry with swapped Debits and Credits (BR-FIN-02).
            </p>
            <div class="form-group mt-3">
              <label class="form-label">Reversal Reason *</label>
              <textarea
                class="form-control"
                rows="3"
                [(ngModel)]="reverseReason"
                placeholder="State the audit reason for cancelling this posted entry..."
                id="input-reverse-reason"></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeReverseModal()">Cancel</button>
            <button
              class="btn btn-danger"
              [disabled]="isSubmitting() || !reverseReason.trim()"
              (click)="confirmReverse()"
              id="btn-confirm-reverse">
              {{ isSubmitting() ? 'Reversing...' : 'Confirm Reversal' }}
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
    .filter-toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 14px 20px;
      margin-bottom: 24px;
      border-radius: var(--radius-lg);
    }
    .filter-group {
      display: flex;
      gap: 12px;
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
    .source-tag {
      font-size: 0.75rem;
      padding: 3px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.06);
      color: var(--text-muted);
    }
    .badge {
      padding: 4px 8px;
      border-radius: 4px;
      font-size: 0.6875rem;
      font-weight: 700;
      text-transform: uppercase;
    }
    .badge-draft {
      background: rgba(245, 158, 11, 0.15);
      color: #fbbf24;
      border: 1px solid rgba(245, 158, 11, 0.3);
    }
    .badge-posted {
      background: rgba(16, 185, 129, 0.15);
      color: #34d399;
      border: 1px solid rgba(16, 185, 129, 0.3);
    }
    .badge-reversed {
      background: rgba(239, 68, 68, 0.15);
      color: #f87171;
      border: 1px solid rgba(239, 68, 68, 0.3);
    }
    .badge-success {
      background: rgba(16, 185, 129, 0.2);
      color: #34d399;
      padding: 6px 12px;
      border-radius: 6px;
    }
    .badge-warning {
      background: rgba(245, 158, 11, 0.2);
      color: #fbbf24;
      padding: 6px 12px;
      border-radius: 6px;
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
      max-height: 90vh;
      overflow-y: auto;
    }
    .modal-wide {
      max-width: 880px;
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
    .lines-section {
      border-top: 1px solid var(--border-color);
      padding-top: 16px;
    }
    .lines-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .lines-header h3 {
      font-size: 1rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0;
    }
    .btn-remove {
      background: transparent;
      border: none;
      color: #f87171;
      font-size: 1.25rem;
      cursor: pointer;
    }
    .balance-card {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 14px 20px;
      background: rgba(255, 255, 255, 0.03);
      border: 1px solid var(--border-color);
      border-radius: var(--radius-md);
    }
    .balance-col {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .balance-val {
      font-size: 1.125rem;
      font-weight: 800;
      color: var(--text-main);
    }
    .details-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
      font-size: 0.875rem;
    }
    .font-mono { font-family: monospace; }
    .mr-2 { margin-right: 8px; }
    .mt-2 { margin-top: 8px; }
    .mt-3 { margin-top: 12px; }
    .mt-4 { margin-top: 16px; }
    .mb-4 { margin-bottom: 16px; }
  `]
})
export class JournalEntriesComponent implements OnInit {
  private readonly financeService = inject(FinanceService);
  private readonly masterDataService = inject(MasterDataService);

  readonly journals = signal<JournalEntry[]>([]);
  readonly accounts = signal<Account[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly showCreateModal = signal<boolean>(false);
  readonly showReverseModal = signal<boolean>(false);
  readonly selectedJournal = signal<JournalEntry | null>(null);
  readonly reversingJournal = signal<JournalEntry | null>(null);

  statusFilter: number | null = null;
  sourceFilter: number | null = null;

  // New Journal Form
  formBranchId = '';
  formDate = new Date().toISOString().substring(0, 10);
  formNarration = '';
  formLines: JournalLineForm[] = [
    { accountId: '', debit: 0, credit: 0, description: '' },
    { accountId: '', debit: 0, credit: 0, description: '' }
  ];

  reverseReason = '';

  ngOnInit(): void {
    this.loadJournals();
    this.loadAccounts();
    this.loadBranches();
  }

  loadJournals(): void {
    this.isLoading.set(true);
    this.financeService.getJournals({
      status: this.statusFilter !== null ? this.statusFilter : undefined,
      sourceType: this.sourceFilter !== null ? this.sourceFilter : undefined,
      page: 1,
      pageSize: 50
    }).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.journals.set(res.data);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to load journal entries.');
      }
    });
  }

  loadAccounts(): void {
    this.financeService.getAccounts(undefined, true).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.accounts.set(res.data);
        }
      }
    });
  }

  loadBranches(): void {
    this.masterDataService.getBranches().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.branches.set(res.data);
          if (res.data.length > 0 && !this.formBranchId) {
            this.formBranchId = res.data[0].id;
          }
        }
      }
    });
  }

  addLine(): void {
    this.formLines.push({ accountId: '', debit: 0, credit: 0, description: '' });
  }

  removeLine(index: number): void {
    if (this.formLines.length > 2) {
      this.formLines.splice(index, 1);
    }
  }

  onDebitChange(line: JournalLineForm): void {
    if (line.debit > 0) {
      line.credit = 0;
    }
  }

  onCreditChange(line: JournalLineForm): void {
    if (line.credit > 0) {
      line.debit = 0;
    }
  }

  totalDebits(): number {
    return this.formLines.reduce((sum, l) => sum + (Number(l.debit) || 0), 0);
  }

  totalCredits(): number {
    return this.formLines.reduce((sum, l) => sum + (Number(l.credit) || 0), 0);
  }

  balanceDifference(): number {
    return Math.abs(this.totalDebits() - this.totalCredits());
  }

  isBalanced(): boolean {
    return this.balanceDifference() < 0.01;
  }

  openCreateModal(): void {
    this.formNarration = '';
    this.formDate = new Date().toISOString().substring(0, 10);
    this.formLines = [
      { accountId: '', debit: 0, credit: 0, description: '' },
      { accountId: '', debit: 0, credit: 0, description: '' }
    ];
    this.errorMessage.set(null);
    this.showCreateModal.set(true);
  }

  closeCreateModal(): void {
    this.showCreateModal.set(false);
  }

  submitJournal(): void {
    if (!this.formBranchId || !this.formNarration.trim()) {
      this.errorMessage.set('Branch and Narration are required.');
      return;
    }

    if (!this.isBalanced() || this.totalDebits() <= 0) {
      this.errorMessage.set('Journal entry must be balanced and have non-zero amounts.');
      return;
    }

    const unassigned = this.formLines.some(l => !l.accountId || (l.debit === 0 && l.credit === 0));
    if (unassigned) {
      this.errorMessage.set('All lines must have an assigned account and a positive debit or credit amount.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const lines: CreateJournalEntryLineRequest[] = this.formLines.map(l => ({
      accountId: l.accountId,
      debit: Number(l.debit) || 0,
      credit: Number(l.credit) || 0,
      description: l.description ? l.description.trim() : undefined
    }));

    const req: CreateJournalEntryRequest = {
      branchId: this.formBranchId,
      date: new Date(this.formDate).toISOString(),
      narration: this.formNarration.trim(),
      lines
    };

    this.financeService.createAndPostJournal(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success && res.data) {
          this.closeCreateModal();
          this.loadJournals();
          this.successMessage.set(`Journal voucher '${res.data.entryNumber}' posted successfully!`);
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to post journal entry.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error creating journal entry.');
      }
    });
  }

  postJournal(j: JournalEntry): void {
    this.financeService.postJournal(j.id).subscribe({
      next: res => {
        if (res.success) {
          this.loadJournals();
          this.successMessage.set(`Voucher '${res.data?.entryNumber}' posted.`);
        }
      },
      error: err => {
        this.errorMessage.set(err.error?.message || 'Failed to post voucher.');
      }
    });
  }

  viewDetails(j: JournalEntry): void {
    this.selectedJournal.set(j);
  }

  closeDetailsModal(): void {
    this.selectedJournal.set(null);
  }

  openReverseModal(j: JournalEntry): void {
    this.reversingJournal.set(j);
    this.reverseReason = '';
    this.showReverseModal.set(true);
  }

  closeReverseModal(): void {
    this.showReverseModal.set(false);
    this.reversingJournal.set(null);
  }

  confirmReverse(): void {
    const j = this.reversingJournal();
    if (!j || !this.reverseReason.trim()) return;

    this.isSubmitting.set(true);
    this.financeService.reverseJournal(j.id, { reason: this.reverseReason }).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeReverseModal();
          this.loadJournals();
          this.successMessage.set(`Voucher '${j.entryNumber}' reversed by offsetting entry '${res.data?.entryNumber}'`);
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to reverse voucher.');
      }
    });
  }

  getSourceName(src: JournalSourceType): string {
    switch (src) {
      case 0: return 'Manual Journal';
      case 1: return 'Sales Invoice';
      case 2: return 'Purchase Bill';
      case 3: return 'Customer Receipt';
      case 4: return 'Supplier Payment';
      case 5: return 'Corporate Expense';
      case 6: return 'Stock Adjustment';
      case 7: return 'Opening Balance';
      default: return 'Other';
    }
  }

  getStatusName(status: JournalEntryStatus): string {
    switch (status) {
      case 0: return 'Draft';
      case 1: return 'Posted';
      case 2: return 'Reversed';
      default: return 'Unknown';
    }
  }

  getStatusBadge(status: JournalEntryStatus): string {
    switch (status) {
      case 0: return 'badge badge-draft';
      case 1: return 'badge badge-posted';
      case 2: return 'badge badge-reversed';
      default: return 'badge';
    }
  }
}
