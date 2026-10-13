import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TaxService } from '../../core/services/tax.service';
import {
  HsnSacCode,
  CreateHsnSacRequest,
  UpdateHsnSacRequest,
  HsnSacType
} from '../../core/models/tax.models';

@Component({
  selector: 'app-hsn-sac-catalog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">HSN & SAC Statutory Catalog</h1>
          <p class="page-subtitle">Harmonized System of Nomenclature (Goods) and Services Accounting Codes for GST classification</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-secondary mr-2" (click)="seedCatalog()" id="btn-seed-hsn">
            ⚡ Seed Plastics (Ch. 39) & Services
          </button>
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-hsn">
            + New HSN/SAC Code
          </button>
        </div>
      </div>

      <!-- KPI Summary Cards -->
      <div class="analytics-grid">
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Total Classification Codes</div>
          <div class="kpi-value">{{ codes().length }}</div>
          <div class="kpi-sub">Goods & Services Master</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">Plastics Raw Materials (Ch. 39)</div>
          <div class="kpi-value text-primary">{{ chapter39Count() }}</div>
          <div class="kpi-sub">Polymers (LDPE/LLDPE/HDPE/PP/PVC)</div>
        </div>
        <div class="glass-panel kpi-card">
          <div class="kpi-label">RCM Reverse Charge Codes</div>
          <div class="kpi-value text-warning">{{ rcmCount() }}</div>
          <div class="kpi-sub">GTA Transport (9965) & Legal (9982)</div>
        </div>
      </div>

      @if (statusMessage()) {
        <div class="alert alert-success mt-3" id="alert-hsn-status">
          ✅ {{ statusMessage() }}
        </div>
      }

      @if (errorMessage()) {
        <div class="alert alert-danger mt-3" id="alert-hsn-error">
          ⚠️ {{ errorMessage() }}
        </div>
      }

      <!-- Search & Filters Toolbar -->
      <div class="glass-panel filter-toolbar mt-3">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="search-input"
            placeholder="Search by code (e.g. 3901) or description..."
            [(ngModel)]="searchTerm"
            (ngModelChange)="onFilterChange()"
            id="input-hsn-search" />
        </div>

        <div class="filter-controls">
          <select class="filter-select" [(ngModel)]="selectedType" (change)="onFilterChange()" id="select-hsn-type">
            <option value="ALL">All Types</option>
            <option [value]="HsnSacType.HSN">Goods (HSN)</option>
            <option [value]="HsnSacType.SAC">Services (SAC)</option>
          </select>

          <select class="filter-select" [(ngModel)]="selectedChapter" (change)="onFilterChange()" id="select-hsn-chapter">
            <option value="">All Chapters</option>
            <option value="39">Chapter 39 (Plastics & Polymers)</option>
            <option value="99">Chapter 99 (Services & Transport)</option>
          </select>
        </div>
      </div>

      <!-- Catalog Table -->
      <div class="glass-panel mt-3">
        <div class="table-container">
          <table class="data-table" id="table-hsn-sac">
            <thead>
              <tr>
                <th>Code</th>
                <th>Type</th>
                <th>Description</th>
                <th>Chapter / Heading</th>
                <th>Default Tax Rate</th>
                <th>Special Provisions</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @if (loading()) {
                <tr>
                  <td colspan="8" class="text-center py-4">
                    <div class="spinner"></div>
                    Loading statutory catalog...
                  </td>
                </tr>
              } @else if (filteredCodes().length === 0) {
                <tr>
                  <td colspan="8" class="text-center py-5 text-muted">
                    No matching HSN/SAC codes found. Click <strong>"Seed Plastics & Services"</strong> to import standard trading classifications.
                  </td>
                </tr>
              } @else {
                @for (item of filteredCodes(); track item.id) {
                  <tr>
                    <td>
                      <span class="code-badge">{{ item.code }}</span>
                      @if (item.isSystem) {
                        <span class="system-tag">SYSTEM</span>
                      }
                    </td>
                    <td>
                      <span class="badge" [class.badge-hsn]="item.type === HsnSacType.HSN" [class.badge-sac]="item.type === HsnSacType.SAC">
                        {{ item.type === HsnSacType.HSN ? 'Goods (HSN)' : 'Service (SAC)' }}
                      </span>
                    </td>
                    <td>
                      <div class="hsn-desc">{{ item.description }}</div>
                    </td>
                    <td>
                      @if (item.chapter) {
                        <span class="chapter-info">Ch. {{ item.chapter }} / Hd. {{ item.heading || '--' }}</span>
                      } @else {
                        <span class="text-muted">--</span>
                      }
                    </td>
                    <td>
                      <strong class="rate-val">{{ item.defaultRatePercent !== undefined && item.defaultRatePercent !== null ? item.defaultRatePercent + '%' : '18%' }}</strong>
                    </td>
                    <td>
                      @if (item.isReverseChargeDefault) {
                        <span class="rcm-badge" title="Reverse Charge Mechanism applies by default">⚡ RCM Applicable</span>
                      } @else {
                        <span class="text-muted">Standard</span>
                      }
                    </td>
                    <td>
                      <span class="status-badge" [class.active]="item.isActive" [class.inactive]="!item.isActive">
                        {{ item.isActive ? 'Active' : 'Inactive' }}
                      </span>
                    </td>
                    <td>
                      <button class="btn-sm btn-outline" (click)="openEditModal(item)">Edit</button>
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
              <h3 class="modal-title">{{ isEditing() ? 'Edit HSN/SAC Code' : 'New Classification Code' }}</h3>
              <button class="modal-close" (click)="closeModal()">✕</button>
            </div>
            <div class="modal-body">
              @if (!isEditing()) {
                <div class="form-row">
                  <div class="form-group flex-1">
                    <label class="form-label">Classification Code *</label>
                    <input type="text" class="form-control" [(ngModel)]="createForm.code" placeholder="e.g. 3901" />
                  </div>
                  <div class="form-group flex-1">
                    <label class="form-label">Classification Type *</label>
                    <select class="form-select" [(ngModel)]="createForm.type">
                      <option [ngValue]="HsnSacType.HSN">Goods (HSN)</option>
                      <option [ngValue]="HsnSacType.SAC">Services (SAC)</option>
                    </select>
                  </div>
                </div>
              }

              <div class="form-group">
                <label class="form-label">Description *</label>
                <textarea
                  class="form-control textarea"
                  rows="3"
                  [ngModel]="isEditing() ? editForm.description : createForm.description"
                  (ngModelChange)="isEditing() ? editForm.description = $event : createForm.description = $event"
                  placeholder="Official statutory description of the goods or service..."></textarea>
              </div>

              <div class="form-row">
                <div class="form-group flex-1">
                  <label class="form-label">Chapter Code</label>
                  <input
                    type="text"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.chapter : createForm.chapter"
                    (ngModelChange)="isEditing() ? editForm.chapter = $event : createForm.chapter = $event"
                    placeholder="e.g. 39" />
                </div>
                <div class="form-group flex-1">
                  <label class="form-label">Heading Code</label>
                  <input
                    type="text"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.heading : createForm.heading"
                    (ngModelChange)="isEditing() ? editForm.heading = $event : createForm.heading = $event"
                    placeholder="e.g. 01" />
                </div>
                <div class="form-group flex-1">
                  <label class="form-label">Default Tax Rate (%)</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [ngModel]="isEditing() ? editForm.defaultRatePercent : createForm.defaultRatePercent"
                    (ngModelChange)="isEditing() ? editForm.defaultRatePercent = $event : createForm.defaultRatePercent = $event"
                    placeholder="18" />
                </div>
              </div>

              <div class="checkbox-row mt-2">
                <label class="checkbox-label">
                  <input
                    type="checkbox"
                    [ngModel]="isEditing() ? editForm.isReverseChargeDefault : createForm.isReverseChargeDefault"
                    (ngModelChange)="isEditing() ? editForm.isReverseChargeDefault = $event : createForm.isReverseChargeDefault = $event" />
                  <span>Reverse Charge Mechanism (RCM) applies by default (e.g. GTA 9965)</span>
                </label>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="closeModal()">Cancel</button>
              <button class="btn btn-primary" (click)="saveCode()" [disabled]="savingCode()">
                {{ savingCode() ? 'Saving...' : 'Save Classification' }}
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
    .kpi-card { padding: 1.25rem; }
    .kpi-label { font-size: 0.85rem; font-weight: 600; color: #64748b; }
    .kpi-value { font-size: 1.85rem; font-weight: 800; color: #0f172a; margin: 0.25rem 0; }
    .kpi-sub { font-size: 0.75rem; color: #94a3b8; }
    .filter-toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 1rem;
      flex-wrap: wrap;
    }
    .search-box {
      position: relative;
      flex: 1;
      min-width: 280px;
    }
    .search-icon {
      position: absolute;
      left: 0.85rem;
      top: 50%;
      transform: translateY(-50%);
      font-size: 0.9rem;
      color: #94a3b8;
    }
    .search-input {
      width: 100%;
      padding: 0.55rem 0.85rem 0.55rem 2.4rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.875rem;
      box-sizing: border-box;
    }
    .search-input:focus {
      outline: none;
      border-color: #3b82f6;
    }
    .filter-controls {
      display: flex;
      gap: 0.75rem;
    }
    .filter-select {
      padding: 0.55rem 0.85rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.875rem;
      background: #ffffff;
    }
    .table-container { overflow-x: auto; }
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
    .badge {
      display: inline-block;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-hsn { background: #dcfce7; color: #166534; }
    .badge-sac { background: #e0f2fe; color: #0369a1; }
    .rcm-badge {
      display: inline-block;
      background: #fef3c7;
      color: #b45309;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 700;
    }
    .hsn-desc {
      font-weight: 500;
      color: #1e293b;
      max-width: 380px;
      line-height: 1.4;
    }
    .chapter-info { font-size: 0.8rem; color: #64748b; }
    .rate-val { font-size: 0.95rem; color: #0f172a; }
    .status-badge {
      display: inline-block;
      padding: 0.2rem 0.55rem;
      border-radius: 12px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .status-badge.active { background: #dcfce7; color: #15803d; }
    .status-badge.inactive { background: #fee2e2; color: #b91c1c; }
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
    .mt-2 { margin-top: 0.75rem; }
    .mt-3 { margin-top: 1rem; }
    .text-center { text-align: center; }
    .text-muted { color: #64748b; }
    .text-primary { color: #2563eb; }
    .text-warning { color: #d97706; }
    .alert { padding: 0.85rem 1.25rem; border-radius: 8px; font-size: 0.875rem; }
    .alert-success { background: #dcfce7; border: 1px solid #86efac; color: #166534; }
    .alert-danger { background: #fee2e2; border: 1px solid #fca5a5; color: #991b1b; }

    /* Modal */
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
    .textarea { resize: vertical; }
    .checkbox-label {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.85rem;
      color: #334155;
      cursor: pointer;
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
export class HsnSacCatalogComponent implements OnInit {
  private readonly taxService = inject(TaxService);

  readonly HsnSacType = HsnSacType;
  readonly codes = signal<HsnSacCode[]>([]);
  readonly loading = signal<boolean>(true);
  readonly statusMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly showModal = signal<boolean>(false);
  readonly isEditing = signal<boolean>(false);
  readonly savingCode = signal<boolean>(false);

  selectedCodeId: string | null = null;
  searchTerm: string = '';
  selectedType: string = 'ALL';
  selectedChapter: string = '';

  createForm: CreateHsnSacRequest = {
    code: '',
    type: HsnSacType.HSN,
    description: '',
    chapter: '39',
    heading: '',
    defaultRatePercent: 18.00,
    isReverseChargeDefault: false
  };

  editForm: UpdateHsnSacRequest = {
    description: '',
    chapter: '',
    heading: '',
    defaultTaxRateId: undefined,
    defaultRatePercent: 18.00,
    isReverseChargeDefault: false,
    isActive: true
  };

  readonly chapter39Count = computed(() => this.codes().filter(c => c.chapter === '39').length);
  readonly rcmCount = computed(() => this.codes().filter(c => c.isReverseChargeDefault).length);

  readonly filteredCodes = computed(() => {
    let list = this.codes();

    if (this.selectedType !== 'ALL') {
      const typeNum = Number(this.selectedType);
      list = list.filter(c => c.type === typeNum);
    }

    if (this.selectedChapter) {
      list = list.filter(c => c.chapter === this.selectedChapter);
    }

    if (this.searchTerm.trim()) {
      const s = this.searchTerm.trim().toLowerCase();
      list = list.filter(c =>
        c.code.toLowerCase().includes(s) ||
        c.description.toLowerCase().includes(s)
      );
    }

    return list;
  });

  ngOnInit(): void {
    this.loadCatalog();
  }

  loadCatalog(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.taxService.getHsnSacCodes().subscribe({
      next: (res) => {
        this.codes.set(res.data || []);
        this.loading.set(false);
      },
      error: (err) => {
        this.errorMessage.set(err.error?.message || 'Failed to load HSN/SAC catalog.');
        this.loading.set(false);
      }
    });
  }

  seedCatalog(): void {
    this.statusMessage.set(null);
    this.taxService.seedPlasticsHsnCatalog().subscribe({
      next: (res) => {
        this.statusMessage.set(`Plastics Chapter 39 & Services classifications initialized (${res.data} codes updated/added).`);
        this.loadCatalog();
        setTimeout(() => this.statusMessage.set(null), 4000);
      },
      error: (err) => {
        this.errorMessage.set(err.error?.message || 'Failed to seed HSN/SAC catalog.');
      }
    });
  }

  onFilterChange(): void {
    // Reactive computed takes care of filtering
  }

  openCreateModal(): void {
    this.isEditing.set(false);
    this.createForm = {
      code: '',
      type: HsnSacType.HSN,
      description: '',
      chapter: '39',
      heading: '',
      defaultRatePercent: 18.00,
      isReverseChargeDefault: false
    };
    this.showModal.set(true);
  }

  openEditModal(item: HsnSacCode): void {
    this.isEditing.set(true);
    this.selectedCodeId = item.id;
    this.editForm = {
      description: item.description,
      chapter: item.chapter || '',
      heading: item.heading || '',
      defaultTaxRateId: item.defaultTaxRateId,
      defaultRatePercent: item.defaultRatePercent,
      isReverseChargeDefault: item.isReverseChargeDefault,
      isActive: item.isActive
    };
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  saveCode(): void {
    this.savingCode.set(true);

    if (this.isEditing() && this.selectedCodeId) {
      this.taxService.updateHsnSac(this.selectedCodeId, this.editForm).subscribe({
        next: () => {
          this.savingCode.set(false);
          this.closeModal();
          this.statusMessage.set('HSN/SAC classification updated successfully.');
          this.loadCatalog();
          setTimeout(() => this.statusMessage.set(null), 3000);
        },
        error: (err) => {
          this.savingCode.set(false);
          alert(err.error?.message || 'Failed to update classification code.');
        }
      });
    } else {
      this.taxService.createHsnSac(this.createForm).subscribe({
        next: () => {
          this.savingCode.set(false);
          this.closeModal();
          this.statusMessage.set('New HSN/SAC code added to catalog.');
          this.loadCatalog();
          setTimeout(() => this.statusMessage.set(null), 3000);
        },
        error: (err) => {
          this.savingCode.set(false);
          alert(err.error?.message || 'Failed to create classification code.');
        }
      });
    }
  }
}
