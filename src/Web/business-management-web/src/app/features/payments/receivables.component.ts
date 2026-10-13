import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PaymentService } from '../../core/services/payment.service';
import {
  ReceivablesSummary,
  CustomerAgingItem,
  CustomerStatement
} from '../../core/models/payment.models';

@Component({
  selector: 'app-receivables',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Accounts Receivable & Debt Aging</h1>
          <p class="page-subtitle">Track customer credit exposure, overdue aging brackets, and full Statement of Account ledgers</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadData()" id="btn-refresh-receivables">
            Refresh Data
          </button>
        </div>
      </div>

      <!-- KPI Summary Cards -->
      <div class="kpi-grid">
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Receivables</div>
          <div class="kpi-value text-primary">₹{{ summary()?.totalReceivables | number:'1.2-2' }}</div>
          <div class="kpi-sub">{{ summary()?.totalCustomersWithBalance || 0 }} Customers with outstanding balance</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Overdue Debt</div>
          <div class="kpi-value text-danger">₹{{ summary()?.totalOverdue | number:'1.2-2' }}</div>
          <div class="kpi-sub">{{ summary()?.overdueCustomersCount || 0 }} Customers past invoice due date</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Overdue Ratio</div>
          <div class="kpi-value" [class.text-warning]="overduePercentage() > 20" [class.text-success]="overduePercentage() <= 20">
            {{ overduePercentage() | number:'1.1-1' }}%
          </div>
          <div class="kpi-sub">Percentage of receivables past due date</div>
        </div>
      </div>

      <!-- Aging Table Card -->
      <div class="glass-panel table-card mt-4">
        <div class="table-header-row">
          <h3>Customer Debt Aging Analysis</h3>
          <span class="text-sm text-muted">Grouped by days past invoice payment terms</span>
        </div>
        <div class="table-responsive">
          <table class="data-table" id="table-customer-aging">
            <thead>
              <tr>
                <th>Customer</th>
                <th>Total Due</th>
                <th>Current (Not Due)</th>
                <th>1 – 30 Days</th>
                <th>31 – 60 Days</th>
                <th>61 – 90 Days</th>
                <th>> 90 Days</th>
                <th>Open Invoices</th>
                <th>Earliest Due</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let item of agingList()">
                <td>
                  <div class="font-bold text-white">{{ item.customerName }}</div>
                  <div class="text-xs text-muted">{{ item.customerCode || 'NO-CODE' }}</div>
                </td>
                <td class="font-bold text-amount">₹{{ item.totalOutstanding | number:'1.2-2' }}</td>
                <td class="text-success">₹{{ item.currentDue | number:'1.2-2' }}</td>
                <td [class.highlight-overdue]="item.overdue1To30 > 0">₹{{ item.overdue1To30 | number:'1.2-2' }}</td>
                <td [class.highlight-overdue]="item.overdue31To60 > 0">₹{{ item.overdue31To60 | number:'1.2-2' }}</td>
                <td [class.highlight-overdue]="item.overdue61To90 > 0">₹{{ item.overdue61To90 | number:'1.2-2' }}</td>
                <td [class.highlight-severe]="item.overdueOver90 > 0">₹{{ item.overdueOver90 | number:'1.2-2' }}</td>
                <td><span class="badge badge-info">{{ item.openInvoicesCount }}</span></td>
                <td class="text-sm text-muted">{{ item.earliestDueDate ? (item.earliestDueDate | date:'mediumDate') : '—' }}</td>
                <td>
                  <button class="btn btn-sm btn-primary-ghost" (click)="openStatement(item)" id="btn-stmt-{{ item.customerId }}">
                    Statement
                  </button>
                </td>
              </tr>
              <tr *ngIf="agingList().length === 0">
                <td colspan="10" class="text-center py-5 text-muted">
                  No customers currently have an outstanding receivable balance.
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Statement of Account Modal -->
      <div class="modal-backdrop" *ngIf="showStatementModal()">
        <div class="modal-card modal-xl">
          <div class="modal-header">
            <div>
              <h3>Statement of Account: {{ statement()?.customerName }}</h3>
              <p class="text-sm text-muted">Customer Code: {{ statement()?.customerCode || '—' }}</p>
            </div>
            <button class="btn-close" (click)="closeStatementModal()">&times;</button>
          </div>
          <div class="modal-body">
            <!-- Date Filter Row -->
            <div class="statement-filter-bar mb-3">
              <div class="filter-inputs">
                <label>From: <input type="date" class="form-control form-control-sm" [(ngModel)]="statementFromDate" /></label>
                <label>To: <input type="date" class="form-control form-control-sm" [(ngModel)]="statementToDate" /></label>
                <button class="btn btn-sm btn-primary" (click)="refreshStatement()">Filter Period</button>
              </div>
              <div class="statement-summary-pills">
                <div class="pill">Opening: <strong>₹{{ statement()?.openingBalance | number:'1.2-2' }}</strong></div>
                <div class="pill text-danger">Debits: <strong>+₹{{ statement()?.totalDebits | number:'1.2-2' }}</strong></div>
                <div class="pill text-success">Credits: <strong>-₹{{ statement()?.totalCredits | number:'1.2-2' }}</strong></div>
                <div class="pill highlight">Closing: <strong>₹{{ statement()?.closingBalance | number:'1.2-2' }}</strong></div>
              </div>
            </div>

            <!-- Ledger Table -->
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Date</th>
                    <th>Document Type</th>
                    <th>Document #</th>
                    <th>Reference</th>
                    <th>Debit (Billed)</th>
                    <th>Credit (Paid/Returned)</th>
                    <th>Running Balance</th>
                    <th>Notes</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let t of statement()?.transactions">
                    <td>{{ t.date | date:'mediumDate' }}</td>
                    <td>
                      <span class="badge" [ngClass]="getDocTypeBadge(t.documentType)">
                        {{ t.documentType }}
                      </span>
                    </td>
                    <td class="font-mono font-bold">{{ t.documentNumber }}</td>
                    <td class="text-muted text-sm">{{ t.referenceNumber || '—' }}</td>
                    <td class="text-danger font-medium">{{ t.debitAmount > 0 ? ('₹' + (t.debitAmount | number:'1.2-2')) : '—' }}</td>
                    <td class="text-success font-medium">{{ t.creditAmount > 0 ? ('₹' + (t.creditAmount | number:'1.2-2')) : '—' }}</td>
                    <td class="font-bold text-amount">₹{{ t.runningBalance | number:'1.2-2' }}</td>
                    <td class="text-muted text-sm">{{ t.notes || '—' }}</td>
                  </tr>
                  <tr *ngIf="!statement()?.transactions?.length">
                    <td colspan="8" class="text-center py-4 text-muted">
                      No ledger transactions found in the specified timeframe.
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeStatementModal()">Close</button>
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
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 1rem; margin-bottom: 1.5rem; }
    .kpi-card { padding: 1.25rem; border-radius: 12px; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .kpi-label { font-size: 0.8rem; text-transform: uppercase; letter-spacing: 0.05em; color: #94a3b8; }
    .kpi-value { font-size: 1.85rem; font-weight: 700; margin: 0.35rem 0; color: #f8fafc; }
    .kpi-sub { font-size: 0.8rem; color: #64748b; }
    .text-primary { color: #38bdf8; }
    .text-danger { color: #ef4444; }
    .text-success { color: #10b981; }
    .text-warning { color: #f59e0b; }
    .text-amount { color: #f8fafc; }
    .table-card { border-radius: 12px; overflow: hidden; background: rgba(30, 41, 59, 0.7); backdrop-filter: blur(12px); border: 1px solid rgba(255, 255, 255, 0.08); }
    .table-header-row { padding: 1.25rem; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid rgba(255, 255, 255, 0.08); }
    .table-header-row h3 { margin: 0; font-size: 1.15rem; color: #f8fafc; }
    .data-table { width: 100%; border-collapse: collapse; text-align: left; }
    .data-table th { background: rgba(15, 23, 42, 0.6); padding: 0.875rem 1rem; font-size: 0.75rem; text-transform: uppercase; letter-spacing: 0.05em; color: #94a3b8; border-bottom: 1px solid rgba(255, 255, 255, 0.08); }
    .data-table td { padding: 0.875rem 1rem; border-bottom: 1px solid rgba(255, 255, 255, 0.04); font-size: 0.875rem; color: #e2e8f0; }
    .data-table tr:hover { background: rgba(255, 255, 255, 0.02); }
    .highlight-overdue { color: #f59e0b; font-weight: 600; }
    .highlight-severe { color: #ef4444; font-weight: 700; }
    .badge { padding: 0.25rem 0.6rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; }
    .badge-info { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .badge-invoice { background: rgba(59, 130, 246, 0.15); color: #60a5fa; }
    .badge-receipt { background: rgba(16, 185, 129, 0.15); color: #34d399; }
    .badge-return { background: rgba(245, 158, 11, 0.15); color: #fbbf24; }
    .btn { padding: 0.5rem 1rem; border-radius: 8px; font-weight: 500; font-size: 0.875rem; cursor: pointer; border: none; transition: all 0.2s; }
    .btn-sm { padding: 0.25rem 0.6rem; font-size: 0.75rem; }
    .btn-secondary { background: rgba(255, 255, 255, 0.08); color: #cbd5e1; }
    .btn-primary { background: linear-gradient(135deg, #3b82f6, #2563eb); color: white; }
    .btn-primary-ghost { background: transparent; color: #38bdf8; border: 1px solid rgba(56, 189, 248, 0.3); }
    .btn-primary-ghost:hover { background: rgba(56, 189, 248, 0.1); }
    .modal-backdrop { position: fixed; inset: 0; background: rgba(0, 0, 0, 0.7); backdrop-filter: blur(4px); display: flex; align-items: center; justify-content: center; z-index: 1000; padding: 1rem; }
    .modal-card { background: #1e293b; border: 1px solid rgba(255, 255, 255, 0.1); border-radius: 16px; width: 100%; max-width: 600px; overflow: hidden; box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5); }
    .modal-xl { max-width: 1000px; }
    .modal-header { display: flex; justify-content: space-between; align-items: center; padding: 1.25rem; border-bottom: 1px solid rgba(255, 255, 255, 0.08); }
    .modal-header h3 { margin: 0; font-size: 1.25rem; color: #f8fafc; }
    .btn-close { background: none; border: none; font-size: 1.5rem; color: #94a3b8; cursor: pointer; }
    .modal-body { padding: 1.25rem; max-height: 75vh; overflow-y: auto; }
    .modal-footer { display: flex; justify-content: flex-end; padding: 1.25rem; border-top: 1px solid rgba(255, 255, 255, 0.08); }
    .statement-filter-bar { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 1rem; background: rgba(15, 23, 42, 0.6); padding: 0.75rem 1rem; border-radius: 10px; }
    .filter-inputs { display: flex; gap: 0.75rem; align-items: center; }
    .statement-summary-pills { display: flex; gap: 0.75rem; }
    .pill { background: rgba(255, 255, 255, 0.04); padding: 0.35rem 0.75rem; border-radius: 6px; font-size: 0.8rem; }
    .pill.highlight { background: rgba(56, 189, 248, 0.15); border: 1px solid rgba(56, 189, 248, 0.3); color: #38bdf8; }
    .form-control-sm { padding: 0.25rem 0.5rem; font-size: 0.8rem; border-radius: 6px; }
  `]
})
export class ReceivablesComponent implements OnInit {
  private readonly paymentService = inject(PaymentService);

  summary = signal<ReceivablesSummary | null>(null);
  agingList = signal<CustomerAgingItem[]>([]);

  // Statement State
  showStatementModal = signal<boolean>(false);
  selectedCustomerId = signal<string>('');
  statement = signal<CustomerStatement | null>(null);
  statementFromDate = new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().split('T')[0];
  statementToDate = new Date().toISOString().split('T')[0];

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.paymentService.getReceivablesSummary().subscribe({
      next: res => { if (res.success && res.data) this.summary.set(res.data); }
    });

    this.paymentService.getCustomerAging().subscribe({
      next: res => { if (res.success && res.data) this.agingList.set(res.data); }
    });
  }

  overduePercentage(): number {
    const s = this.summary();
    if (!s || s.totalReceivables <= 0) return 0;
    return (s.totalOverdue / s.totalReceivables) * 100;
  }

  openStatement(item: CustomerAgingItem): void {
    this.selectedCustomerId.set(item.customerId);
    this.refreshStatement();
    this.showStatementModal.set(true);
  }

  refreshStatement(): void {
    const id = this.selectedCustomerId();
    if (!id) return;

    this.paymentService.getCustomerStatement(id, this.statementFromDate, this.statementToDate).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.statement.set(res.data);
        }
      }
    });
  }

  closeStatementModal(): void {
    this.showStatementModal.set(false);
    this.statement.set(null);
  }

  getDocTypeBadge(type: string): string {
    if (type.includes('Invoice')) return 'badge-invoice';
    if (type.includes('Receipt')) return 'badge-receipt';
    if (type.includes('Return')) return 'badge-return';
    return 'badge-info';
  }
}
