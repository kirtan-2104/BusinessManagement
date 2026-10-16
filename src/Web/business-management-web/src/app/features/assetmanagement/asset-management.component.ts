import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AssetManagementService } from '../../core/services/asset-management.service';
import { ToastService } from '../../core/services/toast.service';
import {
  AssetDto,
  RegisterAssetRequest,
  AssetCategory,
  AssetStatus,
  AssetCondition,
  DepreciationMethod,
  DepreciationLedgerDto,
  RunDepreciationRequest,
  MaintenanceDto,
  MaintenanceType,
  ScheduleMaintenanceRequest,
  CompleteMaintenanceRequest,
  InsurancePolicyDto,
  AddInsurancePolicyRequest,
  DisposalDto,
  DisposalType,
  InitiateDisposalRequest
} from '../../core/models/asset-management.models';

@Component({
  selector: 'app-asset-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="asset-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🏢</span>
            <div>
              <h1 class="page-title">Enterprise Fixed Asset Management</h1>
              <p class="page-subtitle">Track asset lifecycle: acquisition, SLM/WDV depreciation engine, preventive maintenance, insurance & disposals</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadAllData()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button *ngIf="activeTab === 'register'" class="btn btn-primary" (click)="showNewAssetModal = true">
            <span class="icon">➕</span> Register Asset
          </button>
          <button *ngIf="activeTab === 'depreciation'" class="btn btn-success" (click)="showDepreciationModal = true">
            <span class="icon">⚡</span> Run Depreciation
          </button>
          <button *ngIf="activeTab === 'maintenance'" class="btn btn-primary" (click)="showMaintenanceModal = true">
            <span class="icon">🛠️</span> Schedule Maintenance
          </button>
          <button *ngIf="activeTab === 'insurance'" class="btn btn-primary" (click)="showInsuranceModal = true">
            <span class="icon">🛡️</span> Add Policy
          </button>
          <button *ngIf="activeTab === 'disposal'" class="btn btn-danger" (click)="showDisposalModal = true">
            <span class="icon">📦</span> Initiate Disposal
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <section class="kpi-grid">
        <div class="kpi-card">
          <div class="kpi-icon-wrapper blue">🏢</div>
          <div class="kpi-content">
            <span class="kpi-label">Total Assets</span>
            <span class="kpi-value">{{ assets().length }}</span>
            <span class="kpi-subtext">Active fixed assets</span>
          </div>
        </div>

        <div class="kpi-card">
          <div class="kpi-icon-wrapper green">💰</div>
          <div class="kpi-content">
            <span class="kpi-label">Total Gross Cost</span>
            <span class="kpi-value">₹{{ totalGrossCost() | number:'1.2-2' }}</span>
            <span class="kpi-subtext">Acquisition cost</span>
          </div>
        </div>

        <div class="kpi-card">
          <div class="kpi-icon-wrapper purple">📉</div>
          <div class="kpi-content">
            <span class="kpi-label">Net Book Value</span>
            <span class="kpi-value">₹{{ totalNetBookValue() | number:'1.2-2' }}</span>
            <span class="kpi-subtext">After depreciation</span>
          </div>
        </div>

        <div class="kpi-card">
          <div class="kpi-icon-wrapper orange">⚠️</div>
          <div class="kpi-content">
            <span class="kpi-label">Overdue Service</span>
            <span class="kpi-value">{{ overdueMaintenance().length }}</span>
            <span class="kpi-subtext">Maintenance due</span>
          </div>
        </div>
      </section>

      <!-- TABS -->
      <nav class="tabs-nav">
        <button class="tab-btn" [class.active]="activeTab === 'register'" (click)="activeTab = 'register'">
          📋 Fixed Asset Register ({{ assets().length }})
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'depreciation'" (click)="activeTab = 'depreciation'">
          📉 Depreciation Engine
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'maintenance'" (click)="activeTab = 'maintenance'">
          🛠️ Maintenance ({{ overdueMaintenance().length }} Overdue)
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'insurance'" (click)="activeTab = 'insurance'">
          🛡️ Insurance & Warranties
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'disposal'" (click)="activeTab = 'disposal'">
          📦 Disposals & Scrap ({{ disposals().length }})
        </button>
      </nav>

      <!-- TAB 1: ASSET REGISTER -->
      <div *ngIf="activeTab === 'register'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Fixed Asset Master Directory</h3>
            <div class="search-box">
              <input type="text" [(ngModel)]="searchQuery" placeholder="Search code, name, location..." class="search-input" />
            </div>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Code</th>
                  <th>Asset Name</th>
                  <th>Category</th>
                  <th>Location</th>
                  <th>Original Cost</th>
                  <th>Accumulated Depr.</th>
                  <th>Net Book Value</th>
                  <th>Method</th>
                  <th>Condition</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let a of filteredAssets()">
                  <td class="font-mono font-bold">{{ a.assetCode }}</td>
                  <td class="font-bold">{{ a.name }}</td>
                  <td>{{ getCategoryName(a.category) }}</td>
                  <td>{{ a.locationName || '—' }}</td>
                  <td class="font-mono">₹{{ a.totalCost | number:'1.2-2' }}</td>
                  <td class="font-mono text-danger">₹{{ a.accumulatedDepreciation | number:'1.2-2' }}</td>
                  <td class="font-mono font-bold text-success">₹{{ a.netBookValue | number:'1.2-2' }}</td>
                  <td>{{ a.depreciationMethod === 0 ? 'SLM' : 'WDV' }} ({{ a.depreciationRate }}%)</td>
                  <td>
                    <span class="badge" [class.badge-success]="a.condition === 0 || a.condition === 1" [class.badge-warning]="a.condition === 2" [class.badge-danger]="a.condition === 3">
                      {{ getConditionName(a.condition) }}
                    </span>
                  </td>
                  <td>
                    <span class="badge" [class.badge-success]="a.status === 0" [class.badge-danger]="a.status === 1">
                      {{ getStatusName(a.status) }}
                    </span>
                  </td>
                </tr>
                <tr *ngIf="filteredAssets().length === 0">
                  <td colspan="10" class="empty-state">No assets found. Click "Register Asset" to add.</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- TAB 2: DEPRECIATION ENGINE -->
      <div *ngIf="activeTab === 'depreciation'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Depreciation Ledger History</h3>
            <button class="btn btn-sm btn-success" (click)="showDepreciationModal = true">
              ⚡ Run Monthly Depreciation
            </button>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Asset Code</th>
                  <th>Asset Name</th>
                  <th>Period</th>
                  <th>Depreciation Amount</th>
                  <th>Accumulated</th>
                  <th>Net Book Value</th>
                  <th>Posted At</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of depreciationHistory()">
                  <td class="font-mono font-bold">{{ item.assetCode }}</td>
                  <td>{{ item.assetName }}</td>
                  <td>{{ item.month }}/{{ item.year }}</td>
                  <td class="font-mono text-danger font-bold">₹{{ item.depreciationAmount | number:'1.2-2' }}</td>
                  <td class="font-mono">₹{{ item.accumulatedDepreciation | number:'1.2-2' }}</td>
                  <td class="font-mono font-bold text-success">₹{{ item.netBookValue | number:'1.2-2' }}</td>
                  <td>{{ item.postedAt | date:'mediumDate' }}</td>
                </tr>
                <tr *ngIf="depreciationHistory().length === 0">
                  <td colspan="7" class="empty-state">No depreciation posted yet. Click "Run Monthly Depreciation" to calculate.</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- TAB 3: MAINTENANCE -->
      <div *ngIf="activeTab === 'maintenance'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Overdue & Scheduled Maintenance</h3>
            <button class="btn btn-sm btn-primary" (click)="showMaintenanceModal = true">
              ➕ Schedule Maintenance
            </button>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>MNT #</th>
                  <th>Type</th>
                  <th>Scheduled Date</th>
                  <th>Vendor</th>
                  <th>Est. Cost</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let m of overdueMaintenance()">
                  <td class="font-mono font-bold">{{ m.maintenanceNumber }}</td>
                  <td>{{ getMaintenanceTypeName(m.type) }}</td>
                  <td class="text-danger font-bold">{{ m.scheduledDate | date:'mediumDate' }}</td>
                  <td>{{ m.vendorName || '—' }}</td>
                  <td class="font-mono">₹{{ (m.estimatedCost || 0) | number:'1.2-2' }}</td>
                  <td>
                    <span class="badge badge-warning">Overdue</span>
                  </td>
                  <td>
                    <button class="btn btn-xs btn-success" (click)="completeMaintenance(m)">
                      Mark Complete
                    </button>
                  </td>
                </tr>
                <tr *ngIf="overdueMaintenance().length === 0">
                  <td colspan="7" class="empty-state">No overdue maintenance tasks. All equipment up to date!</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- TAB 4: INSURANCE -->
      <div *ngIf="activeTab === 'insurance'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Expiring Insurance Policies (Within 60 Days)</h3>
            <button class="btn btn-sm btn-primary" (click)="showInsuranceModal = true">
              ➕ Add Policy
            </button>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Policy #</th>
                  <th>Insurer</th>
                  <th>Type</th>
                  <th>Sum Insured</th>
                  <th>Annual Premium</th>
                  <th>Expiry Date</th>
                  <th>Days Left</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let p of expiringPolicies()">
                  <td class="font-mono font-bold">{{ p.policyNumber }}</td>
                  <td>{{ p.insurerName }}</td>
                  <td>{{ p.policyType }}</td>
                  <td class="font-mono">₹{{ p.sumInsured | number:'1.2-2' }}</td>
                  <td class="font-mono">₹{{ p.annualPremium | number:'1.2-2' }}</td>
                  <td>{{ p.policyEndDate | date:'mediumDate' }}</td>
                  <td>
                    <span class="badge" [class.badge-danger]="p.daysToExpiry < 15" [class.badge-warning]="p.daysToExpiry >= 15">
                      {{ p.daysToExpiry }} days
                    </span>
                  </td>
                </tr>
                <tr *ngIf="expiringPolicies().length === 0">
                  <td colspan="7" class="empty-state">No policies expiring soon.</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- TAB 5: DISPOSALS -->
      <div *ngIf="activeTab === 'disposal'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Asset Disposals & Write-Offs</h3>
            <button class="btn btn-sm btn-danger" (click)="showDisposalModal = true">
              ➕ Initiate Disposal
            </button>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>DSP #</th>
                  <th>Asset</th>
                  <th>Type</th>
                  <th>Disposal Date</th>
                  <th>Net Book Value</th>
                  <th>Sale Proceeds</th>
                  <th>Gain / (Loss)</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let d of disposals()">
                  <td class="font-mono font-bold">{{ d.disposalNumber }}</td>
                  <td>{{ d.assetCode }}</td>
                  <td>{{ getDisposalTypeName(d.disposalType) }}</td>
                  <td>{{ d.disposalDate | date:'mediumDate' }}</td>
                  <td class="font-mono">₹{{ d.netBookValueAtDisposal | number:'1.2-2' }}</td>
                  <td class="font-mono">₹{{ (d.saleProceeds || 0) | number:'1.2-2' }}</td>
                  <td class="font-mono font-bold" [class.text-success]="d.gainOrLossOnDisposal >= 0" [class.text-danger]="d.gainOrLossOnDisposal < 0">
                    ₹{{ d.gainOrLossOnDisposal | number:'1.2-2' }}
                  </td>
                  <td>
                    <span class="badge" [class.badge-warning]="d.status === 0" [class.badge-info]="d.status === 1" [class.badge-success]="d.status === 2">
                      {{ getDisposalStatusName(d.status) }}
                    </span>
                  </td>
                  <td class="actions-cell">
                    <button class="btn btn-xs btn-outline-info" *ngIf="d.status === 0" (click)="approveDisposal(d.id)">
                      Approve
                    </button>
                    <button class="btn btn-xs btn-success" *ngIf="d.status === 1" (click)="completeDisposal(d.id)">
                      Complete
                    </button>
                  </td>
                </tr>
                <tr *ngIf="disposals().length === 0">
                  <td colspan="9" class="empty-state">No disposals recorded.</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- REGISTER ASSET MODAL -->
      <div *ngIf="showNewAssetModal" class="modal-overlay">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Register New Fixed Asset</h3>
            <button class="close-btn" (click)="showNewAssetModal = false">✕</button>
          </div>
          <div class="modal-body form-grid">
            <div class="form-group">
              <label>Asset Code *</label>
              <input type="text" [(ngModel)]="newAsset.assetCode" placeholder="FA-MACH-001" class="form-control" />
            </div>
            <div class="form-group">
              <label>Asset Name *</label>
              <input type="text" [(ngModel)]="newAsset.name" class="form-control" />
            </div>
            <div class="form-group">
              <label>Category *</label>
              <select [(ngModel)]="newAsset.category" class="form-control">
                <option [ngValue]="0">Land</option>
                <option [ngValue]="1">Building</option>
                <option [ngValue]="2">Plant</option>
                <option [ngValue]="3">Machinery</option>
                <option [ngValue]="4">Furniture</option>
                <option [ngValue]="5">Vehicle</option>
                <option [ngValue]="6">Computer</option>
                <option [ngValue]="7">Software</option>
              </select>
            </div>
            <div class="form-group">
              <label>Location Name</label>
              <input type="text" [(ngModel)]="newAsset.locationName" placeholder="Plant Floor, Head Office" class="form-control" />
            </div>
            <div class="form-group">
              <label>Purchase Date *</label>
              <input type="date" [(ngModel)]="newAsset.purchaseDate" class="form-control" />
            </div>
            <div class="form-group">
              <label>Purchase Cost (₹) *</label>
              <input type="number" [(ngModel)]="newAsset.purchaseCost" class="form-control" />
            </div>
            <div class="form-group">
              <label>Salvage Value (₹)</label>
              <input type="number" [(ngModel)]="newAsset.salvageValue" class="form-control" />
            </div>
            <div class="form-group">
              <label>Depreciation Method</label>
              <select [(ngModel)]="newAsset.depreciationMethod" class="form-control">
                <option [ngValue]="0">Straight Line (SLM)</option>
                <option [ngValue]="1">Written Down Value (WDV)</option>
              </select>
            </div>
            <div class="form-group">
              <label>Depreciation Rate (%)</label>
              <input type="number" [(ngModel)]="newAsset.depreciationRate" placeholder="e.g. 15" class="form-control" />
            </div>
            <div class="form-group">
              <label>Depreciation Start Date</label>
              <input type="date" [(ngModel)]="newAsset.depreciationStartDate" class="form-control" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showNewAssetModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="registerAsset()" [disabled]="!newAsset.assetCode || !newAsset.name || !newAsset.purchaseCost">
              Register
            </button>
          </div>
        </div>
      </div>

      <!-- RUN DEPRECIATION MODAL -->
      <div *ngIf="showDepreciationModal" class="modal-overlay">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Run Monthly Depreciation Engine</h3>
            <button class="close-btn" (click)="showDepreciationModal = false">✕</button>
          </div>
          <div class="modal-body form-grid">
            <div class="form-group">
              <label>Year</label>
              <input type="number" [(ngModel)]="deprYear" class="form-control" />
            </div>
            <div class="form-group">
              <label>Month</label>
              <select [(ngModel)]="deprMonth" class="form-control">
                <option *ngFor="let m of [1,2,3,4,5,6,7,8,9,10,11,12]" [ngValue]="m">Month {{ m }}</option>
              </select>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showDepreciationModal = false">Cancel</button>
            <button class="btn btn-success" (click)="runDepreciation()">Post Depreciation</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .asset-container { padding: 1.5rem; max-width: 1400px; margin: 0 auto; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem; }
    .title-with-badge { display: flex; align-items: center; gap: 0.75rem; }
    .module-icon { font-size: 2rem; background: rgba(59, 130, 246, 0.1); padding: 0.5rem; border-radius: 0.5rem; }
    .page-title { font-size: 1.5rem; font-weight: 700; margin: 0; }
    .page-subtitle { color: #64748b; margin: 0.25rem 0 0; font-size: 0.875rem; }
    .header-actions { display: flex; gap: 0.5rem; }

    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-bottom: 1.5rem; }
    .kpi-card { background: white; padding: 1.25rem; border-radius: 0.75rem; box-shadow: 0 1px 3px rgba(0,0,0,0.05); display: flex; align-items: center; gap: 1rem; border: 1px solid #e2e8f0; }
    .kpi-icon-wrapper { width: 48px; height: 48px; border-radius: 0.5rem; display: flex; align-items: center; justify-content: center; font-size: 1.5rem; }
    .kpi-icon-wrapper.blue { background: #eff6ff; color: #2563eb; }
    .kpi-icon-wrapper.green { background: #f0fdf4; color: #16a34a; }
    .kpi-icon-wrapper.purple { background: #faf5ff; color: #9333ea; }
    .kpi-icon-wrapper.orange { background: #fff7ed; color: #ea580c; }
    .kpi-content { display: flex; flex-direction: column; }
    .kpi-label { font-size: 0.75rem; color: #64748b; font-weight: 600; text-transform: uppercase; }
    .kpi-value { font-size: 1.25rem; font-weight: 700; color: #0f172a; margin: 0.25rem 0; }
    .kpi-subtext { font-size: 0.75rem; color: #94a3b8; }

    .tabs-nav { display: flex; gap: 0.5rem; border-bottom: 2px solid #e2e8f0; margin-bottom: 1.5rem; }
    .tab-btn { padding: 0.75rem 1.25rem; background: none; border: none; font-weight: 600; color: #64748b; cursor: pointer; border-bottom: 2px solid transparent; margin-bottom: -2px; }
    .tab-btn.active { color: #2563eb; border-bottom-color: #2563eb; }

    .table-card { background: white; border-radius: 0.75rem; border: 1px solid #e2e8f0; box-shadow: 0 1px 3px rgba(0,0,0,0.05); }
    .table-header { padding: 1rem 1.25rem; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #e2e8f0; }
    .table-header h3 { margin: 0; font-size: 1rem; font-weight: 600; }
    .search-input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 0.375rem; font-size: 0.875rem; width: 250px; }
    .data-table { width: 100%; border-collapse: collapse; text-align: left; font-size: 0.875rem; }
    .data-table th { padding: 0.75rem 1rem; background: #f8fafc; font-weight: 600; color: #475569; border-bottom: 1px solid #e2e8f0; }
    .data-table td { padding: 0.75rem 1rem; border-bottom: 1px solid #f1f5f9; }
    .data-table tr:hover { background: #f8fafc; }

    .badge { padding: 0.25rem 0.5rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; }
    .badge-info { background: #e0f2fe; color: #0369a1; }
    .badge-success { background: #dcfce7; color: #15803d; }
    .badge-danger { background: #fee2e2; color: #b91c1c; }
    .badge-warning { background: #fef3c7; color: #b45309; }

    .btn { padding: 0.5rem 1rem; border-radius: 0.375rem; font-weight: 600; font-size: 0.875rem; cursor: pointer; border: 1px solid transparent; display: inline-flex; align-items: center; gap: 0.375rem; }
    .btn-primary { background: #2563eb; color: white; }
    .btn-secondary { background: white; border-color: #cbd5e1; color: #334155; }
    .btn-success { background: #16a34a; color: white; }
    .btn-danger { background: #dc2626; color: white; }
    .btn-sm { padding: 0.375rem 0.75rem; font-size: 0.8125rem; }
    .btn-xs { padding: 0.25rem 0.5rem; font-size: 0.75rem; }
    .btn-outline-info { background: white; border-color: #0284c7; color: #0284c7; }

    .modal-overlay { position: fixed; inset: 0; background: rgba(0,0,0,0.5); display: flex; align-items: center; justify-content: center; z-index: 50; }
    .modal-card { background: white; border-radius: 0.75rem; width: 650px; max-width: 90vw; max-height: 90vh; overflow-y: auto; }
    .modal-header { padding: 1rem 1.25rem; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #e2e8f0; }
    .modal-body { padding: 1.25rem; }
    .modal-footer { padding: 1rem 1.25rem; display: flex; justify-content: flex-end; gap: 0.5rem; border-top: 1px solid #e2e8f0; }
    .close-btn { background: none; border: none; font-size: 1.25rem; cursor: pointer; color: #64748b; }

    .form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; }
    .form-group { display: flex; flex-direction: column; gap: 0.375rem; }
    .form-group label { font-size: 0.75rem; font-weight: 600; color: #475569; }
    .form-control { padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 0.375rem; font-size: 0.875rem; }

    .font-mono { font-family: monospace; }
    .font-bold { font-weight: 600; }
    .text-success { color: #16a34a; }
    .text-danger { color: #dc2626; }
    .empty-state { text-align: center; color: #94a3b8; padding: 2rem !important; }
  `]
})
export class AssetManagementComponent implements OnInit {
  private readonly assetService = inject(AssetManagementService);
  private readonly toast = inject(ToastService);

  activeTab: 'register' | 'depreciation' | 'maintenance' | 'insurance' | 'disposal' = 'register';

  // State
  assets = signal<AssetDto[]>([]);
  depreciationHistory = signal<DepreciationLedgerDto[]>([]);
  overdueMaintenance = signal<MaintenanceDto[]>([]);
  expiringPolicies = signal<InsurancePolicyDto[]>([]);
  disposals = signal<DisposalDto[]>([]);

  searchQuery = '';
  showNewAssetModal = false;
  showDepreciationModal = false;
  showMaintenanceModal = false;
  showInsuranceModal = false;
  showDisposalModal = false;

  newAsset: RegisterAssetRequest = {
    assetCode: '',
    name: '',
    category: AssetCategory.Machinery,
    purchaseDate: new Date().toISOString().split('T')[0],
    purchaseCost: 0,
    salvageValue: 0,
    depreciationMethod: DepreciationMethod.StraightLine,
    depreciationRate: 15,
    depreciationStartDate: new Date().toISOString().split('T')[0]
  };

  deprYear = new Date().getFullYear();
  deprMonth = new Date().getMonth() + 1;

  ngOnInit() {
    this.loadAllData();
  }

  loadAllData() {
    this.assetService.getAssets().subscribe({
      next: res => { if (res.data) this.assets.set(res.data); }
    });
    this.assetService.getOverdueMaintenance().subscribe({
      next: res => { if (res.data) this.overdueMaintenance.set(res.data); }
    });
    this.assetService.getExpiringPolicies(60).subscribe({
      next: res => { if (res.data) this.expiringPolicies.set(res.data); }
    });
    this.assetService.getDisposals().subscribe({
      next: res => { if (res.data) this.disposals.set(res.data); }
    });
  }

  totalGrossCost = () => this.assets().reduce((acc, a) => acc + (a.totalCost || 0), 0);
  totalNetBookValue = () => this.assets().reduce((acc, a) => acc + (a.netBookValue || 0), 0);

  filteredAssets() {
    if (!this.searchQuery) return this.assets();
    const q = this.searchQuery.toLowerCase();
    return this.assets().filter(a =>
      a.assetCode.toLowerCase().includes(q) ||
      a.name.toLowerCase().includes(q) ||
      (a.locationName && a.locationName.toLowerCase().includes(q))
    );
  }

  registerAsset() {
    this.assetService.registerAsset(this.newAsset).subscribe({
      next: res => {
        if (res.success) {
          this.toast.success('Asset registered successfully');
          this.showNewAssetModal = false;
          this.loadAllData();
        }
      },
      error: err => this.toast.error(err?.error?.message || 'Registration failed')
    });
  }

  runDepreciation() {
    this.assetService.runDepreciation({ year: this.deprYear, month: this.deprMonth }).subscribe({
      next: res => {
        if (res.data) {
          this.toast.success(`Depreciation posted for ${res.data.length} assets`);
          this.depreciationHistory.set(res.data);
          this.showDepreciationModal = false;
          this.loadAllData();
        }
      },
      error: err => this.toast.error(err?.error?.message || 'Depreciation run failed')
    });
  }

  completeMaintenance(m: MaintenanceDto) {
    const cost = prompt('Enter actual maintenance cost (₹):', (m.estimatedCost || 0).toString());
    if (cost === null) return;
    this.assetService.completeMaintenance(m.id, {
      actualCost: parseFloat(cost) || 0,
      completionNotes: 'Routine servicing completed'
    }).subscribe({
      next: () => {
        this.toast.success('Maintenance completed');
        this.loadAllData();
      }
    });
  }

  approveDisposal(id: string) {
    this.assetService.approveDisposal(id).subscribe({
      next: () => {
        this.toast.success('Disposal approved');
        this.loadAllData();
      }
    });
  }

  completeDisposal(id: string) {
    this.assetService.completeDisposal(id).subscribe({
      next: () => {
        this.toast.success('Disposal completed');
        this.loadAllData();
      }
    });
  }

  getCategoryName(cat: number): string {
    const names = ['Land', 'Building', 'Plant', 'Machinery', 'Furniture', 'Vehicle', 'Computer', 'Software', 'Other'];
    return names[cat] || 'Unknown';
  }

  getConditionName(cond: number): string {
    const names = ['New', 'Good', 'Fair', 'Poor'];
    return names[cond] || 'Good';
  }

  getStatusName(status: number): string {
    const names = ['Active', 'Disposed', 'Under Maintenance', 'Scrapped', 'Impaired', 'Transferred'];
    return names[status] || 'Active';
  }

  getMaintenanceTypeName(type: number): string {
    const names = ['Preventive', 'Corrective', 'Predictive', 'Emergency'];
    return names[type] || 'Maintenance';
  }

  getDisposalTypeName(type: number): string {
    const names = ['Sale', 'Scrap', 'Donation', 'Write-Off', 'Exchange'];
    return names[type] || 'Disposal';
  }

  getDisposalStatusName(status: number): string {
    const names = ['Pending', 'Approved', 'Completed'];
    return names[status] || 'Pending';
  }
}
