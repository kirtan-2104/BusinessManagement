import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService } from '../../core/services/finance.service';
import {
  FiscalYear,
  FinancialPeriod,
  FiscalPeriodStatus,
  CreateFiscalYearRequest
} from '../../core/models/finance.models';

@Component({
  selector: 'app-financial-periods',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Fiscal Years & Financial Periods</h1>
          <p class="page-subtitle">Period close controls, operational posting locking, and fiscal year rollover (BR-FIN-03)</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-fiscal-year">
            + Open New Fiscal Year
          </button>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger mb-4">
        {{ errorMessage() }}
      </div>
      <div *ngIf="successMessage()" class="alert alert-success mb-4">
        {{ successMessage() }}
      </div>

      <div *ngIf="isLoading()" class="loading-state">
        <div class="spinner"></div>
        <p>Loading financial periods...</p>
      </div>

      <div *ngIf="!isLoading() && fiscalYears().length === 0" class="empty-state glass-panel">
        <div class="empty-icon">📅</div>
        <h3>No Fiscal Years Defined</h3>
        <p>Create a fiscal year (e.g. 1 April to 31 March) to initialize 12 accounting control periods.</p>
        <button class="btn btn-primary mt-3" (click)="openCreateModal()">
          Open Fiscal Year
        </button>
      </div>

      <!-- Fiscal Years Accordion / Grid -->
      <div *ngIf="!isLoading() && fiscalYears().length > 0" class="years-stack">
        <div *ngFor="let fy of fiscalYears()" class="glass-panel fy-card">
          <div class="fy-header">
            <div>
              <div class="fy-title-row">
                <h2 class="fy-title">{{ fy.name }}</h2>
                <span class="badge" [class.badge-active]="!fy.isClosed" [class.badge-inactive]="fy.isClosed">
                  {{ fy.isClosed ? 'Closed Year' : 'Active Fiscal Year' }}
                </span>
              </div>
              <p class="fy-subtitle">
                {{ fy.startDate | date:'dd MMM yyyy' }} — {{ fy.endDate | date:'dd MMM yyyy' }}
              </p>
            </div>
            <div class="fy-actions" *ngIf="!fy.isClosed">
              <button class="btn btn-sm btn-outline-danger" (click)="closeYear(fy)">
                Finalize & Close Year
              </button>
            </div>
          </div>

          <!-- Monthly Periods Grid -->
          <div class="periods-grid mt-4">
            <div *ngFor="let p of fy.periods" class="period-item" [ngClass]="getPeriodCardClass(p)">
              <div class="period-top">
                <span class="period-num">P{{ p.periodNumber }}</span>
                <span [ngClass]="getStatusBadge(p.status)">
                  {{ getStatusName(p.status) }}
                </span>
              </div>
              <div class="period-name">{{ p.name }}</div>
              <div class="period-dates">
                {{ p.startDate | date:'dd MMM' }} – {{ p.endDate | date:'dd MMM' }}
              </div>
              <div class="period-actions mt-3" *ngIf="!fy.isClosed">
                <button
                  *ngIf="p.status === 1"
                  class="btn btn-xs btn-outline"
                  (click)="closePeriod(p)"
                  title="Block further postings (BR-FIN-03)">
                  Close
                </button>
                <button
                  *ngIf="p.status === 1"
                  class="btn btn-xs btn-outline-secondary"
                  (click)="lockPeriod(p)"
                  title="Audit lock period">
                  Lock
                </button>
                <button
                  *ngIf="p.status !== 1"
                  class="btn btn-xs btn-outline-success"
                  (click)="reopenPeriod(p)"
                  title="Re-open for adjustments">
                  Reopen
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- New Fiscal Year Modal -->
      <div *ngIf="showModal()" class="modal-backdrop">
        <div class="glass-panel modal-content">
          <div class="modal-header">
            <h2>Initialize New Fiscal Year</h2>
            <button class="btn-close" (click)="closeModal()">×</button>
          </div>
          <div class="modal-body">
            <div class="form-group">
              <label class="form-label">Fiscal Year Name *</label>
              <input
                type="text"
                class="form-control"
                [(ngModel)]="formName"
                placeholder="e.g. FY 2026-27 or FY 2026"
                id="input-fy-name" />
            </div>

            <div class="form-grid mt-3">
              <div class="form-group">
                <label class="form-label">Start Date *</label>
                <input
                  type="date"
                  class="form-control"
                  [(ngModel)]="formStartDate"
                  id="input-fy-start" />
              </div>
              <div class="form-group">
                <label class="form-label">End Date *</label>
                <input
                  type="date"
                  class="form-control"
                  [(ngModel)]="formEndDate"
                  id="input-fy-end" />
              </div>
            </div>

            <div class="info-callout mt-3">
              💡 <strong>Automatic Period Generation:</strong> Submitting will automatically compute and generate 12 monthly financial control periods between the start and end dates.
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeModal()">Cancel</button>
            <button
              class="btn btn-primary"
              [disabled]="isSubmitting() || !formName.trim()"
              (click)="submitFiscalYear()"
              id="btn-save-fiscal-year">
              {{ isSubmitting() ? 'Initializing...' : 'Create Fiscal Year' }}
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
    .years-stack {
      display: flex;
      flex-direction: column;
      gap: 24px;
    }
    .fy-card {
      padding: 24px;
      border-radius: var(--radius-lg);
    }
    .fy-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid var(--border-color);
      padding-bottom: 16px;
    }
    .fy-title-row {
      display: flex;
      align-items: center;
      gap: 12px;
    }
    .fy-title {
      font-size: 1.25rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0;
    }
    .fy-subtitle {
      font-size: 0.875rem;
      color: var(--text-dim);
      margin: 4px 0 0 0;
    }
    .periods-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
      gap: 14px;
    }
    .period-item {
      padding: 14px;
      border-radius: var(--radius-md);
      background: rgba(255, 255, 255, 0.02);
      border: 1px solid var(--border-color);
      transition: var(--transition);
    }
    .period-open {
      border-color: rgba(16, 185, 129, 0.3);
      background: rgba(16, 185, 129, 0.03);
    }
    .period-closed {
      border-color: rgba(239, 68, 68, 0.3);
      background: rgba(239, 68, 68, 0.03);
    }
    .period-locked {
      border-color: rgba(107, 114, 128, 0.3);
      background: rgba(107, 114, 128, 0.03);
    }
    .period-top {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 8px;
    }
    .period-num {
      font-size: 0.75rem;
      font-weight: 700;
      color: var(--text-dim);
    }
    .period-name {
      font-size: 0.9375rem;
      font-weight: 700;
      color: var(--text-main);
    }
    .period-dates {
      font-size: 0.75rem;
      color: var(--text-muted);
      margin-top: 4px;
    }
    .period-actions {
      display: flex;
      gap: 6px;
    }
    .badge {
      padding: 3px 6px;
      border-radius: 4px;
      font-size: 0.625rem;
      font-weight: 700;
      text-transform: uppercase;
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
    .badge-open {
      background: rgba(16, 185, 129, 0.15);
      color: #34d399;
    }
    .badge-closed {
      background: rgba(239, 68, 68, 0.15);
      color: #f87171;
    }
    .badge-locked {
      background: rgba(156, 163, 175, 0.15);
      color: #9ca3af;
    }
    .info-callout {
      padding: 12px;
      border-radius: var(--radius-md);
      background: rgba(99, 102, 241, 0.08);
      border: 1px solid rgba(99, 102, 241, 0.2);
      font-size: 0.8125rem;
      color: var(--text-muted);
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
      max-width: 540px;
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
    .btn-xs {
      padding: 4px 8px;
      font-size: 0.6875rem;
      border-radius: 4px;
    }
    .btn-outline-danger {
      background: transparent;
      border: 1px solid rgba(239, 68, 68, 0.5);
      color: #f87171;
    }
    .btn-outline-danger:hover {
      background: rgba(239, 68, 68, 0.1);
    }
    .btn-outline-success {
      background: transparent;
      border: 1px solid rgba(16, 185, 129, 0.5);
      color: #34d399;
    }
    .btn-outline-secondary {
      background: transparent;
      border: 1px solid var(--border-color);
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
    .mt-3 { margin-top: 12px; }
    .mt-4 { margin-top: 16px; }
    .mb-4 { margin-bottom: 16px; }
  `]
})
export class FinancialPeriodsComponent implements OnInit {
  private readonly financeService = inject(FinanceService);

  readonly fiscalYears = signal<FiscalYear[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly showModal = signal<boolean>(false);

  formName = '';
  formStartDate = '';
  formEndDate = '';

  ngOnInit(): void {
    this.loadFiscalYears();
  }

  loadFiscalYears(): void {
    this.isLoading.set(true);
    this.financeService.getFiscalYears().subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.fiscalYears.set(res.data);
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to load fiscal years.');
      }
    });
  }

  openCreateModal(): void {
    const currentYear = new Date().getFullYear();
    this.formName = `FY ${currentYear}-${currentYear + 1}`;
    this.formStartDate = `${currentYear}-04-01`;
    this.formEndDate = `${currentYear + 1}-03-31`;
    this.errorMessage.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  submitFiscalYear(): void {
    if (!this.formName.trim() || !this.formStartDate || !this.formEndDate) {
      this.errorMessage.set('Name, Start Date, and End Date are required.');
      return;
    }

    this.isSubmitting.set(true);
    const req: CreateFiscalYearRequest = {
      name: this.formName.trim(),
      startDate: new Date(this.formStartDate).toISOString(),
      endDate: new Date(this.formEndDate).toISOString()
    };

    this.financeService.createFiscalYear(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeModal();
          this.loadFiscalYears();
          this.successMessage.set(`Fiscal Year '${this.formName}' initialized with 12 monthly periods!`);
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to create fiscal year.');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.error?.message || 'Server error creating fiscal year.');
      }
    });
  }

  closeYear(fy: FiscalYear): void {
    if (!confirm(`Are you sure you want to close '${fy.name}'? This will lock all periods for this year.`)) return;

    this.financeService.closeFiscalYear(fy.id).subscribe({
      next: res => {
        if (res.success) {
          this.loadFiscalYears();
          this.successMessage.set(`Fiscal Year '${fy.name}' is now closed.`);
        }
      },
      error: err => {
        this.errorMessage.set(err.error?.message || 'Failed to close fiscal year.');
      }
    });
  }

  closePeriod(p: FinancialPeriod): void {
    this.financeService.closePeriod(p.id).subscribe({
      next: res => {
        if (res.success) {
          this.loadFiscalYears();
          this.successMessage.set(`Period '${p.name}' is CLOSED. Postings are now blocked (BR-FIN-03).`);
        }
      },
      error: err => {
        this.errorMessage.set(err.error?.message || 'Failed to close period.');
      }
    });
  }

  lockPeriod(p: FinancialPeriod): void {
    this.financeService.lockPeriod(p.id).subscribe({
      next: res => {
        if (res.success) {
          this.loadFiscalYears();
          this.successMessage.set(`Period '${p.name}' is LOCKED.`);
        }
      },
      error: err => {
        this.errorMessage.set(err.error?.message || 'Failed to lock period.');
      }
    });
  }

  reopenPeriod(p: FinancialPeriod): void {
    this.financeService.reopenPeriod(p.id).subscribe({
      next: res => {
        if (res.success) {
          this.loadFiscalYears();
          this.successMessage.set(`Period '${p.name}' is REOPENED.`);
        }
      },
      error: err => {
        this.errorMessage.set(err.error?.message || 'Failed to reopen period.');
      }
    });
  }

  getStatusName(status: FiscalPeriodStatus): string {
    switch (status) {
      case 1: return 'Open';
      case 2: return 'Closed';
      case 3: return 'Locked';
      default: return 'Unknown';
    }
  }

  getStatusBadge(status: FiscalPeriodStatus): string {
    switch (status) {
      case 1: return 'badge badge-open';
      case 2: return 'badge badge-closed';
      case 3: return 'badge badge-locked';
      default: return 'badge';
    }
  }

  getPeriodCardClass(p: FinancialPeriod): string {
    switch (p.status) {
      case 1: return 'period-open';
      case 2: return 'period-closed';
      case 3: return 'period-locked';
      default: return '';
    }
  }
}
