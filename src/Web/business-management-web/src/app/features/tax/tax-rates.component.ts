import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TaxService } from '../../core/services/tax.service';
import {
  TaxRate,
  CreateTaxRateRequest,
  UpdateTaxRateRequest,
  TaxRegime
} from '../../core/models/tax.models';

@Component({
  selector: 'app-tax-rates',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Tax Rates & Schedules</h1>
          <p class="page-subtitle">Effective-dated statutory tax rates, component splits (CGST/SGST/IGST/VAT), and timeline management</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-secondary mr-2" (click)="seedStandardRates()" id="btn-seed-tax-rates">
            ⚡ Seed Standard GST Rates
          </button>
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-tax-rate">
            + New Tax Rate
          </button>
        </div>
      </div>

      <!-- KPI Summary Cards -->
      <div class="analytics-grid">
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Tax Schedules</div>
          <div class="kpi-value">{{ rates().length }}</div>
          <div class="kpi-sub">Configured in Tenant</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Active GST Rates (India)</div>
          <div class="kpi-value text-success">{{ gstCount() }}</div>
          <div class="kpi-sub">Dual-component (CGST+SGST / IGST)</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">International VAT Rates</div>
          <div class="kpi-value text-primary">{{ vatCount() }}</div>
          <div class="kpi-sub">Single-rate Value Added Tax</div>
        </div>
      </div>

      @if (statusMessage()) {
        <div class="alert alert-success mt-3" id="alert-rate-status">
          ✅ {{ statusMessage() }}
        </div>
      }

      @if (errorMessage()) {
        <div class="alert alert-danger mt-3" id="alert-rate-error">
          ⚠️ {{ errorMessage() }}
        </div>
      }

      <!-- Rates Table -->
      <div class="glass-panel mt-4">
        <div class="table-container">
          <table class="data-table" id="table-tax-rates">
            <thead>
              <tr>
                <th>Code</th>
                <th>Rate Name</th>
                <th>Regime</th>
                <th>Total Rate</th>
                <th>Component Breakdown</th>
                <th>Effective Range</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @if (loading()) {
                <tr>
                  <td colspan="8" class="text-center py-4">
                    <div class="spinner"></div>
                    Loading statutory rates...
                  </td>
                </tr>
              } @else if (rates().length === 0) {
                <tr>
                  <td colspan="8" class="text-center py-5 text-muted">
                    No tax rates found. Click <strong>"Seed Standard GST Rates"</strong> to load defaults (0%, 5%, 12%, 18%, 28%).
                  </td>
                </tr>
              } @else {
                @for (rate of rates(); track rate.id) {
                  <tr>
                    <td>
                      <span class="code-badge">{{ rate.code }}</span>
                      @if (rate.isSystem) {
                        <span class="system-tag">SYSTEM</span>
                      }
                    </td>
                    <td>
                      <div class="rate-name">{{ rate.name }}</div>
                      @if (rate.description) {
                        <div class="rate-desc">{{ rate.description }}</div>
                      }
                    </td>
                    <td>
                      <span class="badge" [class.badge-gst]="rate.regime === TaxRegime.GST_India" [class.badge-vat]="rate.regime === TaxRegime.VAT_Standard">
                        {{ getRegimeLabel(rate.regime) }}
                      </span>
                    </td>
                    <td>
                      <strong class="rate-total">{{ rate.ratePercent | number:'1.2-2' }}%</strong>
                    </td>
                    <td>
                      @if (rate.regime === TaxRegime.GST_India) {
                        <div class="split-info">
                          <span>Intra: <strong>CGST {{ rate.cgstRate }}% + SGST {{ rate.sgstRate }}%</strong></span>
                          <span>Inter: <strong>IGST {{ rate.igstRate }}%</strong></span>
                        </div>
                      } @else if (rate.regime === TaxRegime.VAT_Standard) {
                        <div class="split-info">
                          <span>Standard VAT: <strong>{{ rate.vatRate }}%</strong></span>
                        </div>
                      } @else {
                        <span>0%</span>
                      }
                    </td>
                    <td>
                      <div class="date-range">
                        <span>From: {{ rate.effectiveFrom ? (rate.effectiveFrom | date:'dd MMM yyyy') : 'Beginning' }}</span>
                        <span class="text-muted">To: {{ rate.effectiveTo ? (rate.effectiveTo | date:'dd MMM yyyy') : 'Open-ended' }}</span>
                      </div>
                    </td>
                    <td>
                      <span class="status-badge" [class.active]="rate.isActive" [class.inactive]="!rate.isActive">
                        {{ rate.isActive ? 'Active' : 'Inactive' }}
                      </span>
                    </td>
                    <td>
                      <button class="btn-sm btn-outline" (click)="openEditModal(rate)">Edit</button>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        </div>
      </div>

      <!-- Create / Edit Modal -->
      @if (showModal()) {
        <div class="modal-backdrop" (click)="closeModal()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h3 class="modal-title">{{ isEditing() ? 'Edit Tax Rate' : 'New Statutory Tax Rate' }}</h3>
              <button class="modal-close" (click)="closeModal()">✕</button>
            </div>
            <div class="modal-body">
              @if (!isEditing()) {
                <div class="form-row">
                  <div class="form-group flex-1">
                    <label class="form-label">Rate Code *</label>
                    <input type="text" class="form-control" [(ngModel)]="createForm.code" placeholder="e.g. GST_18" />
                  </div>
                  <div class="form-group flex-1">
                    <label class="form-label">Regime *</label>
                    <select class="form-select" [(ngModel)]="createForm.regime" (change)="onModalRegimeChange()">
                      <option [ngValue]="TaxRegime.GST_India">GST India</option>
                      <option [ngValue]="TaxRegime.VAT_Standard">VAT Standard</option>
                    </select>
                  </div>
                </div>
              }

              <div class="form-group">
                <label class="form-label">Display Name *</label>
                <input
                  type="text"
                  class="form-control"
                  [ngModel]="isEditing() ? editForm.name : createForm.name"
                  (ngModelChange)="isEditing() ? editForm.name = $event : createForm.name = $event"
                  placeholder="e.g. GST 18% (Standard Rate)" />
              </div>

              <div class="form-row">
                <div class="form-group flex-1">
                  <label class="form-label">Total Rate (%) *</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.ratePercent : createForm.ratePercent"
                    (ngModelChange)="onTotalRateChange($event)" />
                </div>
                <div class="form-group flex-1">
                  <label class="form-label">CGST Rate (%)</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.cgstRate : createForm.cgstRate"
                    (ngModelChange)="isEditing() ? editForm.cgstRate = $event : createForm.cgstRate = $event" />
                </div>
                <div class="form-group flex-1">
                  <label class="form-label">SGST Rate (%)</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.sgstRate : createForm.sgstRate"
                    (ngModelChange)="isEditing() ? editForm.sgstRate = $event : createForm.sgstRate = $event" />
                </div>
                <div class="form-group flex-1">
                  <label class="form-label">IGST Rate (%)</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.igstRate : createForm.igstRate"
                    (ngModelChange)="isEditing() ? editForm.igstRate = $event : createForm.igstRate = $event" />
                </div>
              </div>

              <div class="form-row">
                <div class="form-group flex-1">
                  <label class="form-label">Effective From *</label>
                  <input
                    type="date"
                    class="form-control"
                    [ngModel]="isEditing() ? editDateFrom : createDateFrom"
                    (ngModelChange)="isEditing() ? editDateFrom = $event : createDateFrom = $event" />
                </div>
                <div class="form-group flex-1">
                  <label class="form-label">Effective To (Optional)</label>
                  <input
                    type="date"
                    class="form-control"
                    [ngModel]="isEditing() ? editDateTo : createDateTo"
                    (ngModelChange)="isEditing() ? editDateTo = $event : createDateTo = $event" />
                </div>
              </div>

              <div class="form-group">
                <label class="form-label">Description / Statutory Reference</label>
                <input
                  type="text"
                  class="form-control"
                  [ngModel]="isEditing() ? editForm.description : createForm.description"
                  (ngModelChange)="isEditing() ? editForm.description = $event : createForm.description = $event"
                  placeholder="e.g. Schedule III Rate for Polymers" />
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="closeModal()">Cancel</button>
              <button class="btn btn-primary" (click)="saveRate()" [disabled]="savingRate()">
                {{ savingRate() ? 'Saving...' : 'Save Rate' }}
              </button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .page-container {
      padding: 1.5rem;
      max-width: 1400px;
      margin: 0 auto;
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
    }
    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: #0f172a;
      margin: 0;
    }
    .page-subtitle {
      font-size: 0.9rem;
      color: #64748b;
      margin-top: 0.25rem;
    }
    .analytics-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 1.25rem;
      margin-bottom: 1.5rem;
    }
    @media (max-width: 768px) {
      .analytics-grid { grid-template-columns: 1fr; }
    }
    .glass-panel {
      background: rgba(255, 255, 255, 0.85);
      backdrop-filter: blur(12px);
      border: 1px solid rgba(226, 232, 240, 0.8);
      border-radius: 14px;
      padding: 1.25rem;
      box-shadow: 0 4px 16px rgba(0, 0, 0, 0.04);
    }
    .kpi-card {
      padding: 1.25rem;
    }
    .kpi-label {
      font-size: 0.85rem;
      font-weight: 600;
      color: #64748b;
    }
    .kpi-value {
      font-size: 1.85rem;
      font-weight: 800;
      color: #0f172a;
      margin: 0.25rem 0;
    }
    .kpi-sub {
      font-size: 0.75rem;
      color: #94a3b8;
    }
    .table-container {
      overflow-x: auto;
    }
    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.875rem;
    }
    .data-table th {
      background: #f8fafc;
      color: #475569;
      font-weight: 600;
      text-align: left;
      padding: 0.85rem 1rem;
      border-bottom: 2px solid #e2e8f0;
    }
    .data-table td {
      padding: 0.85rem 1rem;
      border-bottom: 1px solid #f1f5f9;
      vertical-align: middle;
    }
    .code-badge {
      display: inline-block;
      font-family: monospace;
      font-weight: 700;
      background: #f1f5f9;
      color: #1e293b;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
    }
    .system-tag {
      font-size: 0.65rem;
      background: #e0e7ff;
      color: #4338ca;
      font-weight: 700;
      padding: 0.15rem 0.35rem;
      border-radius: 4px;
      margin-left: 0.35rem;
    }
    .rate-name { font-weight: 600; color: #1e293b; }
    .rate-desc { font-size: 0.75rem; color: #64748b; margin-top: 0.15rem; }
    .rate-total { font-size: 1rem; color: #0f172a; }
    .split-info {
      display: flex;
      flex-direction: column;
      font-size: 0.75rem;
      color: #475569;
    }
    .date-range {
      display: flex;
      flex-direction: column;
      font-size: 0.75rem;
    }
    .status-badge {
      display: inline-block;
      padding: 0.2rem 0.55rem;
      border-radius: 12px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .status-badge.active { background: #dcfce7; color: #15803d; }
    .status-badge.inactive { background: #fee2e2; color: #b91c1c; }
    .badge {
      display: inline-block;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-gst { background: #e0f2fe; color: #0369a1; }
    .badge-vat { background: #f3e8ff; color: #7e22ce; }
    .btn {
      padding: 0.55rem 1.15rem;
      border-radius: 8px;
      font-weight: 600;
      font-size: 0.85rem;
      cursor: pointer;
      border: none;
      transition: all 0.15s ease;
    }
    .btn-primary { background: linear-gradient(135deg, #2563eb, #1d4ed8); color: #fff; }
    .btn-secondary { background: #f1f5f9; color: #334155; }
    .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #334155; border-radius: 6px; padding: 0.35rem 0.75rem; }
    .btn-outline:hover { background: #f8fafc; border-color: #94a3b8; }
    .mr-2 { margin-right: 0.5rem; }
    .mt-3 { margin-top: 1rem; }
    .mt-4 { margin-top: 1.5rem; }
    .text-center { text-align: center; }
    .text-muted { color: #64748b; }
    .text-success { color: #16a34a; }
    .text-primary { color: #2563eb; }
    .alert { padding: 0.85rem 1.25rem; border-radius: 8px; font-size: 0.875rem; }
    .alert-success { background: #dcfce7; border: 1px solid #86efac; color: #166534; }
    .alert-danger { background: #fee2e2; border: 1px solid #fca5a5; color: #991b1b; }

    /* Modal Styles */
    .modal-backdrop {
      position: fixed;
      top: 0; left: 0; width: 100vw; height: 100vh;
      background: rgba(15, 23, 42, 0.45);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
    }
    .modal-dialog {
      background: #ffffff;
      border-radius: 16px;
      width: 100%;
      max-width: 600px;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.1), 0 10px 10px -5px rgba(0, 0, 0, 0.04);
      overflow: hidden;
    }
    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 1.25rem 1.5rem;
      border-bottom: 1px solid #f1f5f9;
    }
    .modal-title { margin: 0; font-size: 1.15rem; font-weight: 700; color: #0f172a; }
    .modal-close { background: none; border: none; font-size: 1.25rem; cursor: pointer; color: #64748b; }
    .modal-body { padding: 1.5rem; }
    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 0.75rem;
      padding: 1.25rem 1.5rem;
      border-top: 1px solid #f1f5f9;
      background: #f8fafc;
    }
    .form-group { margin-bottom: 1rem; }
    .form-row { display: flex; gap: 0.75rem; }
    .flex-1 { flex: 1; }
    .form-label { display: block; font-size: 0.8rem; font-weight: 600; color: #334155; margin-bottom: 0.35rem; }
    .form-control, .form-select {
      width: 100%;
      padding: 0.55rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.875rem;
      box-sizing: border-box;
    }
    .spinner {
      width: 24px;
      height: 24px;
      border: 2px solid #e2e8f0;
      border-top-color: #3b82f6;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
      display: inline-block;
      margin-right: 0.5rem;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class TaxRatesComponent implements OnInit {
  private readonly taxService = inject(TaxService);

  readonly TaxRegime = TaxRegime;
  readonly rates = signal<TaxRate[]>([]);
  readonly loading = signal<boolean>(true);
  readonly statusMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly showModal = signal<boolean>(false);
  readonly isEditing = signal<boolean>(false);
  readonly savingRate = signal<boolean>(false);

  selectedRateId: string | null = null;

  createForm: CreateTaxRateRequest = {
    code: '',
    name: '',
    regime: TaxRegime.GST_India,
    ratePercent: 18.00,
    cgstRate: 9.00,
    sgstRate: 9.00,
    igstRate: 18.00,
    effectiveFrom: new Date().toISOString().substring(0, 10),
    effectiveTo: undefined,
    vatRate: 0,
    cessRate: 0,
    description: ''
  };

  createDateFrom: string = new Date().toISOString().substring(0, 10);
  createDateTo: string = '';

  editForm: UpdateTaxRateRequest = {
    name: '',
    ratePercent: 18.00,
    cgstRate: 9.00,
    sgstRate: 9.00,
    igstRate: 18.00,
    effectiveFrom: '',
    effectiveTo: undefined,
    vatRate: 0,
    cessRate: 0,
    isActive: true,
    description: ''
  };

  editDateFrom: string = '';
  editDateTo: string = '';

  readonly gstCount = computed(() => this.rates().filter(r => r.regime === TaxRegime.GST_India && r.isActive).length);
  readonly vatCount = computed(() => this.rates().filter(r => r.regime === TaxRegime.VAT_Standard && r.isActive).length);

  ngOnInit(): void {
    this.loadRates();
  }

  loadRates(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.taxService.getTaxRates().subscribe({
      next: (res) => {
        this.rates.set(res.data || []);
        this.loading.set(false);
      },
      error: (err) => {
        this.errorMessage.set(err.error?.message || 'Failed to load statutory tax rates.');
        this.loading.set(false);
      }
    });
  }

  seedStandardRates(): void {
    this.statusMessage.set(null);
    this.taxService.seedStandardRates().subscribe({
      next: (res) => {
        this.statusMessage.set(`Standard GST and VAT schedules initialized (${res.data} rates added).`);
        this.loadRates();
        setTimeout(() => this.statusMessage.set(null), 4000);
      },
      error: (err) => {
        this.errorMessage.set(err.error?.message || 'Failed to seed standard tax schedules.');
      }
    });
  }

  openCreateModal(): void {
    this.isEditing.set(false);
    this.createForm = {
      code: '',
      name: '',
      regime: TaxRegime.GST_India,
      ratePercent: 18.00,
      cgstRate: 9.00,
      sgstRate: 9.00,
      igstRate: 18.00,
      effectiveFrom: new Date().toISOString().substring(0, 10),
      effectiveTo: undefined,
      vatRate: 0,
      cessRate: 0,
      description: ''
    };
    this.createDateFrom = new Date().toISOString().substring(0, 10);
    this.createDateTo = '';
    this.showModal.set(true);
  }

  openEditModal(rate: TaxRate): void {
    this.isEditing.set(true);
    this.selectedRateId = rate.id;
    this.editForm = {
      name: rate.name,
      ratePercent: rate.ratePercent,
      cgstRate: rate.cgstRate,
      sgstRate: rate.sgstRate,
      igstRate: rate.igstRate,
      effectiveFrom: rate.effectiveFrom,
      effectiveTo: rate.effectiveTo,
      vatRate: rate.vatRate,
      cessRate: rate.cessRate,
      isActive: rate.isActive,
      description: rate.description || ''
    };
    this.editDateFrom = rate.effectiveFrom ? rate.effectiveFrom.substring(0, 10) : '';
    this.editDateTo = rate.effectiveTo ? rate.effectiveTo.substring(0, 10) : '';
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  onModalRegimeChange(): void {
    this.onTotalRateChange(this.createForm.ratePercent);
  }

  onTotalRateChange(val: number): void {
    const rate = Number(val) || 0;
    if (this.isEditing()) {
      this.editForm.ratePercent = rate;
      const half = Math.round((rate / 2) * 100) / 100;
      this.editForm.cgstRate = half;
      this.editForm.sgstRate = half;
      this.editForm.igstRate = rate;
    } else {
      this.createForm.ratePercent = rate;
      if (this.createForm.regime === TaxRegime.GST_India) {
        const half = Math.round((rate / 2) * 100) / 100;
        this.createForm.cgstRate = half;
        this.createForm.sgstRate = half;
        this.createForm.igstRate = rate;
        this.createForm.vatRate = 0;
      } else {
        this.createForm.cgstRate = 0;
        this.createForm.sgstRate = 0;
        this.createForm.igstRate = 0;
        this.createForm.vatRate = rate;
      }
    }
  }

  saveRate(): void {
    this.savingRate.set(true);

    if (this.isEditing() && this.selectedRateId) {
      this.editForm.effectiveFrom = this.editDateFrom ? new Date(this.editDateFrom).toISOString() : new Date().toISOString();
      this.editForm.effectiveTo = this.editDateTo ? new Date(this.editDateTo).toISOString() : undefined;

      this.taxService.updateTaxRate(this.selectedRateId, this.editForm).subscribe({
        next: () => {
          this.savingRate.set(false);
          this.closeModal();
          this.statusMessage.set('Tax rate updated successfully.');
          this.loadRates();
          setTimeout(() => this.statusMessage.set(null), 3000);
        },
        error: (err) => {
          this.savingRate.set(false);
          alert(err.error?.message || 'Failed to update tax rate.');
        }
      });
    } else {
      this.createForm.effectiveFrom = this.createDateFrom ? new Date(this.createDateFrom).toISOString() : new Date().toISOString();
      this.createForm.effectiveTo = this.createDateTo ? new Date(this.createDateTo).toISOString() : undefined;

      this.taxService.createTaxRate(this.createForm).subscribe({
        next: () => {
          this.savingRate.set(false);
          this.closeModal();
          this.statusMessage.set('New tax rate created successfully.');
          this.loadRates();
          setTimeout(() => this.statusMessage.set(null), 3000);
        },
        error: (err) => {
          this.savingRate.set(false);
          alert(err.error?.message || 'Failed to create tax rate.');
        }
      });
    }
  }

  getRegimeLabel(regime: TaxRegime): string {
    switch (regime) {
      case TaxRegime.GST_India: return 'GST India';
      case TaxRegime.VAT_Standard: return 'VAT Standard';
      case TaxRegime.SalesTax_US: return 'US Sales Tax';
      default: return 'None';
    }
  }
}
