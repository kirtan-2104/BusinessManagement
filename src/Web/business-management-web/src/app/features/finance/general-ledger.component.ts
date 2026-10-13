import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService } from '../../core/services/finance.service';
import {
  Account,
  AccountClassification,
  AccountLedgerStatement,
  TrialBalanceReport,
  JournalSourceType
} from '../../core/models/finance.models';

@Component({
  selector: 'app-general-ledger',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">General Ledger & Trial Balance</h1>
          <p class="page-subtitle">Sub-ledger statement running balances, audit trails, and financial statement equality proofs (BR-FIN-01)</p>
        </div>
      </div>

      <!-- Main Navigation Tabs -->
      <div class="view-tabs mb-4">
        <button
          class="view-tab-btn"
          [class.active]="activeTab === 'statement'"
          (click)="setTab('statement')">
          📖 Account Ledger Statement
        </button>
        <button
          class="view-tab-btn"
          [class.active]="activeTab === 'trial-balance'"
          (click)="setTab('trial-balance')">
          ⚖️ Trial Balance Report
        </button>
      </div>

      <!-- Tab 1: Account Ledger Statement -->
      <div *ngIf="activeTab === 'statement'">
        <!-- Filter Toolbar -->
        <div class="glass-panel filter-toolbar mb-4">
          <div class="filter-group">
            <select class="form-control" [(ngModel)]="selectedAccountId" (change)="loadStatement()" id="select-ledger-account">
              <option value="">Select Account Head</option>
              <option *ngFor="let acc of accounts()" [value]="acc.id">
                {{ acc.code }} - {{ acc.name }} ({{ getClassificationName(acc.classification) }})
              </option>
            </select>
            <input type="date" class="form-control" [(ngModel)]="fromDate" (change)="loadStatement()" title="From Date" />
            <input type="date" class="form-control" [(ngModel)]="toDate" (change)="loadStatement()" title="To Date" />
          </div>
          <button class="btn btn-secondary" (click)="loadStatement()" id="btn-refresh-statement">
            Refresh Statement
          </button>
        </div>

        <!-- Summary KPI Cards -->
        <div *ngIf="statement()" class="analytics-grid mb-4">
          <div class="glass-panel kpi-card">
            <div class="kpi-label">Opening Balance</div>
            <div class="kpi-value">₹{{ statement()?.openingBalance | number:'1.2-2' }}</div>
            <div class="kpi-sub">As of {{ statement()?.fromDate | date:'dd MMM yyyy' }}</div>
          </div>
          <div class="glass-panel kpi-card">
            <div class="kpi-label">Period Debits</div>
            <div class="kpi-value text-primary">₹{{ statement()?.totalDebits | number:'1.2-2' }}</div>
            <div class="kpi-sub">Total Debit Movements</div>
          </div>
          <div class="glass-panel kpi-card">
            <div class="kpi-label">Period Credits</div>
            <div class="kpi-value text-danger">₹{{ statement()?.totalCredits | number:'1.2-2' }}</div>
            <div class="kpi-sub">Total Credit Movements</div>
          </div>
          <div class="glass-panel kpi-card">
            <div class="kpi-label">Closing Balance</div>
            <div class="kpi-value text-success font-bold">₹{{ statement()?.closingBalance | number:'1.2-2' }}</div>
            <div class="kpi-sub">As of {{ statement()?.toDate | date:'dd MMM yyyy' }}</div>
          </div>
        </div>

        <!-- Statement Transactions Table -->
        <div class="glass-panel table-card">
          <div *ngIf="isLoadingStatement()" class="loading-state">
            <div class="spinner"></div>
            <p>Computing ledger statement running balances...</p>
          </div>

          <div *ngIf="!isLoadingStatement() && (!statement() || statement()?.transactions?.length === 0)" class="empty-state">
            <div class="empty-icon">📖</div>
            <h3>No transactions in selected period</h3>
            <p>Pick an active ledger account and date range to inspect transaction lines.</p>
          </div>

          <div *ngIf="!isLoadingStatement() && statement() && statement()!.transactions.length > 0" class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Date</th>
                  <th>Voucher #</th>
                  <th>Source</th>
                  <th>Memo / Description</th>
                  <th style="text-align: right;">Debit (₹)</th>
                  <th style="text-align: right;">Credit (₹)</th>
                  <th style="text-align: right;">Running Balance (₹)</th>
                </tr>
              </thead>
              <tbody>
                <tr class="opening-row">
                  <td colspan="4" class="font-bold text-muted">
                    OPENING BALANCE B/F (as of {{ statement()?.fromDate | date:'dd MMM yyyy' }})
                  </td>
                  <td style="text-align: right;">-</td>
                  <td style="text-align: right;">-</td>
                  <td style="text-align: right;" class="font-mono font-bold">
                    ₹{{ statement()?.openingBalance | number:'1.2-2' }}
                  </td>
                </tr>
                <tr *ngFor="let t of statement()?.transactions">
                  <td>{{ t.date | date:'dd MMM yyyy' }}</td>
                  <td>
                    <span class="font-mono font-bold">{{ t.entryNumber }}</span>
                    <div *ngIf="t.sourceDocumentNumber" class="text-xs text-dim">
                      Ref: {{ t.sourceDocumentNumber }}
                    </div>
                  </td>
                  <td>
                    <span class="source-tag">{{ getSourceName(t.sourceType) }}</span>
                  </td>
                  <td>{{ t.narration }}</td>
                  <td style="text-align: right;" class="font-mono">
                    {{ t.debit > 0 ? ('₹' + (t.debit | number:'1.2-2')) : '-' }}
                  </td>
                  <td style="text-align: right;" class="font-mono">
                    {{ t.credit > 0 ? ('₹' + (t.credit | number:'1.2-2')) : '-' }}
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold">
                    ₹{{ t.runningBalance | number:'1.2-2' }}
                  </td>
                </tr>
                <tr class="closing-row">
                  <td colspan="4" class="font-bold text-main">
                    CLOSING BALANCE C/F (as of {{ statement()?.toDate | date:'dd MMM yyyy' }})
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-primary">
                    ₹{{ statement()?.totalDebits | number:'1.2-2' }}
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-danger">
                    ₹{{ statement()?.totalCredits | number:'1.2-2' }}
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-success">
                    ₹{{ statement()?.closingBalance | number:'1.2-2' }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- Tab 2: Trial Balance Report -->
      <div *ngIf="activeTab === 'trial-balance'">
        <!-- Filter Toolbar -->
        <div class="glass-panel filter-toolbar mb-4">
          <div class="filter-group">
            <label class="form-label mr-2">As of Date:</label>
            <input type="date" class="form-control" [(ngModel)]="asOfDate" (change)="loadTrialBalance()" id="input-tb-date" />
          </div>
          <button class="btn btn-secondary" (click)="loadTrialBalance()" id="btn-refresh-tb">
            Recompute Trial Balance
          </button>
        </div>

        <!-- Balanced Equality Proof Card -->
        <div *ngIf="trialBalance()" class="glass-panel proof-banner mb-4" [class.proof-balanced]="trialBalance()?.isBalanced" [class.proof-unbalanced]="!trialBalance()?.isBalanced">
          <div class="proof-icon">
            {{ trialBalance()?.isBalanced ? '⚖️' : '⚠️' }}
          </div>
          <div class="proof-info">
            <h2 class="proof-title">
              {{ trialBalance()?.isBalanced ? 'Double-Entry Accounting Equality Verified' : 'Imbalance Detected' }}
            </h2>
            <p class="proof-desc">
              Total Net Debits: <strong>₹{{ trialBalance()?.totalDebit | number:'1.2-2' }}</strong> |
              Total Net Credits: <strong>₹{{ trialBalance()?.totalCredit | number:'1.2-2' }}</strong> |
              Difference: <strong>₹{{ trialBalance()?.difference | number:'1.2-2' }}</strong>
            </p>
          </div>
          <div class="proof-badge">
            <span class="badge" [class.badge-active]="trialBalance()?.isBalanced" [class.badge-inactive]="!trialBalance()?.isBalanced">
              {{ trialBalance()?.isBalanced ? 'BALANCED (BR-FIN-01)' : 'UNBALANCED' }}
            </span>
          </div>
        </div>

        <!-- Trial Balance Table -->
        <div class="glass-panel table-card">
          <div *ngIf="isLoadingTb()" class="loading-state">
            <div class="spinner"></div>
            <p>Aggregating general ledger account balances...</p>
          </div>

          <div *ngIf="!isLoadingTb() && trialBalance()?.accounts?.length" class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Code</th>
                  <th>Account Name</th>
                  <th>Classification</th>
                  <th style="text-align: right;">Gross Debits (₹)</th>
                  <th style="text-align: right;">Gross Credits (₹)</th>
                  <th style="text-align: right;">Net Debit (₹)</th>
                  <th style="text-align: right;">Net Credit (₹)</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let acc of trialBalance()?.accounts">
                  <td class="font-mono font-bold">{{ acc.accountCode }}</td>
                  <td>{{ acc.accountName }}</td>
                  <td>
                    <span class="category-tag">{{ getClassificationName(acc.classification) }}</span>
                  </td>
                  <td style="text-align: right;" class="font-mono text-dim">
                    {{ acc.totalDebit > 0 ? ('₹' + (acc.totalDebit | number:'1.2-2')) : '-' }}
                  </td>
                  <td style="text-align: right;" class="font-mono text-dim">
                    {{ acc.totalCredit > 0 ? ('₹' + (acc.totalCredit | number:'1.2-2')) : '-' }}
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-primary">
                    {{ acc.netDebit > 0 ? ('₹' + (acc.netDebit | number:'1.2-2')) : '-' }}
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-danger">
                    {{ acc.netCredit > 0 ? ('₹' + (acc.netCredit | number:'1.2-2')) : '-' }}
                  </td>
                </tr>
              </tbody>
              <tfoot>
                <tr class="total-row">
                  <td colspan="5" class="font-bold text-main" style="text-align: right;">
                    TRIAL BALANCE TOTALS:
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-primary">
                    ₹{{ trialBalance()?.totalDebit | number:'1.2-2' }}
                  </td>
                  <td style="text-align: right;" class="font-mono font-bold text-danger">
                    ₹{{ trialBalance()?.totalCredit | number:'1.2-2' }}
                  </td>
                </tr>
              </tfoot>
            </table>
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
    .view-tabs {
      display: flex;
      gap: 12px;
    }
    .view-tab-btn {
      padding: 10px 20px;
      border-radius: var(--radius-md);
      font-size: 0.875rem;
      font-weight: 700;
      background: rgba(255, 255, 255, 0.04);
      border: 1px solid var(--border-color);
      color: var(--text-muted);
      cursor: pointer;
      transition: var(--transition);
    }
    .view-tab-btn:hover {
      background: rgba(255, 255, 255, 0.08);
      color: var(--text-main);
    }
    .view-tab-btn.active {
      background: var(--primary);
      border-color: var(--primary);
      color: #ffffff;
      box-shadow: 0 4px 12px rgba(99, 102, 241, 0.25);
    }
    .filter-toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 14px 20px;
      border-radius: var(--radius-lg);
      flex-wrap: wrap;
      gap: 12px;
    }
    .filter-group {
      display: flex;
      gap: 12px;
      align-items: center;
      flex-wrap: wrap;
    }
    .analytics-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 16px;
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
      font-size: 1.75rem;
      font-weight: 800;
      color: var(--text-main);
    }
    .kpi-sub {
      font-size: 0.8125rem;
      color: var(--text-dim);
      margin-top: 6px;
    }
    .proof-banner {
      display: flex;
      align-items: center;
      gap: 20px;
      padding: 20px 24px;
      border-radius: var(--radius-lg);
    }
    .proof-balanced {
      border: 1px solid rgba(16, 185, 129, 0.3);
      background: rgba(16, 185, 129, 0.06);
    }
    .proof-unbalanced {
      border: 1px solid rgba(239, 68, 68, 0.3);
      background: rgba(239, 68, 68, 0.06);
    }
    .proof-icon {
      font-size: 2.25rem;
    }
    .proof-info {
      flex: 1;
    }
    .proof-title {
      font-size: 1.125rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0 0 4px 0;
    }
    .proof-desc {
      font-size: 0.875rem;
      color: var(--text-muted);
      margin: 0;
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
    .opening-row td {
      background: rgba(255, 255, 255, 0.03);
      border-top: 1px solid var(--border-color);
      border-bottom: 1px solid var(--border-color);
    }
    .closing-row td {
      background: rgba(255, 255, 255, 0.05);
      border-top: 2px solid var(--border-color);
      font-weight: 700;
    }
    .total-row td {
      padding: 16px 18px;
      font-size: 1rem;
      background: rgba(255, 255, 255, 0.05);
      border-top: 2px solid var(--border-color);
    }
    .badge {
      padding: 6px 12px;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 700;
      letter-spacing: 0.05em;
    }
    .badge-active {
      background: rgba(16, 185, 129, 0.2);
      color: #34d399;
    }
    .badge-inactive {
      background: rgba(239, 68, 68, 0.2);
      color: #f87171;
    }
    .category-tag {
      font-size: 0.75rem;
      padding: 3px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.05);
      color: var(--text-muted);
    }
    .source-tag {
      font-size: 0.75rem;
      padding: 3px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.06);
      color: var(--text-muted);
    }
    .font-mono { font-family: monospace; }
    .loading-state, .empty-state {
      padding: 60px 20px;
      text-align: center;
    }
    .empty-icon {
      font-size: 3rem;
      margin-bottom: 12px;
    }
    .mr-2 { margin-right: 8px; }
    .mb-4 { margin-bottom: 16px; }
  `]
})
export class GeneralLedgerComponent implements OnInit {
  private readonly financeService = inject(FinanceService);

  activeTab: 'statement' | 'trial-balance' = 'statement';

  readonly accounts = signal<Account[]>([]);
  readonly statement = signal<AccountLedgerStatement | null>(null);
  readonly trialBalance = signal<TrialBalanceReport | null>(null);

  readonly isLoadingStatement = signal<boolean>(false);
  readonly isLoadingTb = signal<boolean>(false);

  selectedAccountId = '';
  fromDate = new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().substring(0, 10);
  toDate = new Date().toISOString().substring(0, 10);
  asOfDate = new Date().toISOString().substring(0, 10);

  ngOnInit(): void {
    this.loadAccounts();
    this.loadTrialBalance();
  }

  setTab(tab: 'statement' | 'trial-balance'): void {
    this.activeTab = tab;
    if (tab === 'trial-balance' && !this.trialBalance()) {
      this.loadTrialBalance();
    }
  }

  loadAccounts(): void {
    this.financeService.getAccounts().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.accounts.set(res.data);
          if (res.data.length > 0 && !this.selectedAccountId) {
            this.selectedAccountId = res.data[0].id;
            this.loadStatement();
          }
        }
      }
    });
  }

  loadStatement(): void {
    if (!this.selectedAccountId) return;

    this.isLoadingStatement.set(true);
    this.financeService.getAccountStatement(
      this.selectedAccountId,
      new Date(this.fromDate).toISOString(),
      new Date(this.toDate).toISOString()
    ).subscribe({
      next: res => {
        this.isLoadingStatement.set(false);
        if (res.success && res.data) {
          this.statement.set(res.data);
        }
      },
      error: () => {
        this.isLoadingStatement.set(false);
      }
    });
  }

  loadTrialBalance(): void {
    this.isLoadingTb.set(true);
    this.financeService.getTrialBalance(new Date(this.asOfDate).toISOString()).subscribe({
      next: res => {
        this.isLoadingTb.set(false);
        if (res.success && res.data) {
          this.trialBalance.set(res.data);
        }
      },
      error: () => {
        this.isLoadingTb.set(false);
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
      default: return 'Other';
    }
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
}
