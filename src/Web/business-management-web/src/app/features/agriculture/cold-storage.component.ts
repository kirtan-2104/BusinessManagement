import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AgricultureService } from '../../core/services/agriculture.service';
import { ToastService } from '../../core/services/toast.service';
import {
  StorageBinDto,
  StorageEnvironmentalLogDto,
  StorageType,
  StorageCondition,
  CreateStorageBinRequest,
  UpdateStorageTargetsRequest,
  LogStorageEnvironmentRequest
} from '../../core/models/agriculture.models';

@Component({
  selector: 'app-cold-storage',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="agriculture-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">❄️</span>
            <div>
              <h1 class="page-title">Cold Storage & Silo Facilities</h1>
              <p class="page-subtitle">Monitor silo utilization, controlled atmosphere chambers, and cold-chain environmental telemetry</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadAllData()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-outline" (click)="openLogEnvironmentModal()">
            <span class="icon">🌡️</span> Log Reading
          </button>
          <button class="btn btn-primary" (click)="openCreateBinModal()">
            <span class="icon">➕</span> Add Storage Bin
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Capacity</span>
          <span class="stat-value">{{ getTotalCapacityMT() | number:'1.0-0' }} MT</span>
          <span class="stat-desc">{{ bins().length }} storage bins & silos</span>
        </div>
        <div class="stat-card stat-primary">
          <span class="stat-label">Current Utilization</span>
          <span class="stat-value">{{ getTotalUtilizationMT() | number:'1.1-1' }} MT</span>
          <span class="stat-desc">{{ getOverallOccupancyPercentage() | number:'1.1-1' }}% overall full</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Available Space</span>
          <span class="stat-value">{{ getTotalAvailableMT() | number:'1.1-1' }} MT</span>
          <span class="stat-desc">Remaining volume</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Cold Chain Rooms</span>
          <span class="stat-value">{{ getColdStorageCount() }}</span>
          <span class="stat-desc">Temperature-controlled</span>
        </div>
        <div class="stat-card" [class.stat-warning]="getCriticalTelemetryCount() > 0">
          <span class="stat-label">Sensor Readings</span>
          <span class="stat-value">{{ envLogs().length }}</span>
          <span class="stat-desc">{{ getCriticalTelemetryCount() }} alerts / warnings</span>
        </div>
      </div>

      <!-- MAIN TABS -->
      <div class="tabs-header">
        <button
          class="tab-btn"
          [class.active]="activeTab === 'bins'"
          (click)="activeTab = 'bins'">
          🏢 Storage Bins & Silos ({{ bins().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'logs'"
          (click)="activeTab = 'logs'">
          🌡️ Environmental Telemetry Logs ({{ envLogs().length }})
        </button>
      </div>

      <!-- TAB 1: BINS -->
      <section *ngIf="activeTab === 'bins'" class="tab-content">
        <!-- FILTER BAR -->
        <div class="filter-bar">
          <div class="search-box">
            <span class="search-icon">🔍</span>
            <input
              type="text"
              class="input-search"
              placeholder="Search by bin code, facility name..."
              [(ngModel)]="binSearch" />
          </div>

          <div class="filter-pills">
            <button
              class="filter-pill"
              [class.active]="binTypeFilter === null"
              (click)="binTypeFilter = null">
              All Types
            </button>
            <button
              class="filter-pill"
              [class.active]="binTypeFilter === StorageType.ColdStorage"
              (click)="binTypeFilter = StorageType.ColdStorage">
              Cold Storage
            </button>
            <button
              class="filter-pill"
              [class.active]="binTypeFilter === StorageType.GrainSilo"
              (click)="binTypeFilter = StorageType.GrainSilo">
              Grain Silos
            </button>
            <button
              class="filter-pill"
              [class.active]="binTypeFilter === StorageType.DryWarehouse"
              (click)="binTypeFilter = StorageType.DryWarehouse">
              Dry Warehouse
            </button>
          </div>
        </div>

        <!-- BINS TABLE -->
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Bin Code & Facility</th>
                <th>Storage Type</th>
                <th>Capacity (MT)</th>
                <th>Utilization Progress</th>
                <th>Target Climate</th>
                <th>Status</th>
                <th>Notes</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let b of filteredBins()">
                <td>
                  <div class="cell-main">
                    <span class="font-bold text-primary">{{ b.binCode }}</span>
                    <span class="sub-text">{{ b.facilityName }}</span>
                  </div>
                </td>
                <td>
                  <span class="badge-tag" [ngClass]="getStorageTypeBadgeClass(b.storageType)">
                    {{ getStorageTypeName(b.storageType) }}
                  </span>
                </td>
                <td>{{ b.capacityMT | number:'1.0-0' }} MT</td>
                <td>
                  <div class="progress-cell">
                    <div class="progress-bar-bg">
                      <div
                        class="progress-bar-fill"
                        [style.width.%]="(b.currentUtilizationMT / b.capacityMT) * 100"
                        [ngClass]="getUtilizationClass(b.currentUtilizationMT, b.capacityMT)">
                      </div>
                    </div>
                    <span class="progress-label">
                      {{ b.currentUtilizationMT | number:'1.1-1' }} / {{ b.capacityMT }} MT
                      ({{ ((b.currentUtilizationMT / b.capacityMT) * 100) | number:'1.0-0' }}%)
                    </span>
                  </div>
                </td>
                <td>
                  <div class="climate-targets">
                    <span>🌡️ {{ b.targetTemperatureCelsius }}°C</span>
                    <span>💧 {{ b.targetHumidityPercentage }}% RH</span>
                  </div>
                </td>
                <td>
                  <span class="status-badge" [class.badge-success]="b.isOperational" [class.badge-warning]="!b.isOperational">
                    {{ b.isOperational ? 'Operational' : 'Maintenance' }}
                  </span>
                </td>
                <td>{{ b.notes || '—' }}</td>
                <td class="text-right">
                  <div class="action-buttons">
                    <button
                      class="btn-sm btn-outline"
                      title="Adjust Targets"
                      (click)="openAdjustTargetsModal(b)">
                      ⚙️ Targets
                    </button>
                    <button
                      *ngIf="b.isOperational"
                      class="btn-sm btn-outline text-warning"
                      (click)="setOperational(b.id, false)">
                      Pause
                    </button>
                    <button
                      *ngIf="!b.isOperational"
                      class="btn-sm btn-primary"
                      (click)="setOperational(b.id, true)">
                      Activate
                    </button>
                  </div>
                </td>
              </tr>
              <tr *ngIf="filteredBins().length === 0">
                <td colspan="8" class="empty-state">No storage bins found matching criteria.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 2: TELEMETRY LOGS -->
      <section *ngIf="activeTab === 'logs'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Timestamp</th>
                <th>Storage Bin</th>
                <th>Recorded Temperature</th>
                <th>Recorded Humidity</th>
                <th>Condition</th>
                <th>Remarks</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let l of envLogs()">
                <td>{{ l.logTimestamp | date:'medium' }}</td>
                <td class="font-bold text-primary">{{ l.binCode }}</td>
                <td class="font-bold">{{ l.recordedTemperatureCelsius }}°C</td>
                <td class="font-bold">{{ l.recordedHumidityPercentage }}% RH</td>
                <td>
                  <span class="status-badge" [ngClass]="getConditionStatusClass(l.conditionStatus)">
                    {{ getConditionStatusName(l.conditionStatus) }}
                  </span>
                </td>
                <td>{{ l.remarks || '—' }}</td>
              </tr>
              <tr *ngIf="envLogs().length === 0">
                <td colspan="6" class="empty-state">No environmental telemetry logs recorded yet.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- MODAL: ADD BIN -->
      <div *ngIf="showCreateBinModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Add New Storage Facility / Silo</h3>
            <button class="btn-close" (click)="showCreateBinModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Facility Name *</label>
                <input type="text" [(ngModel)]="newBin.facilityName" placeholder="e.g. Central Agri Cold Hub" class="form-input" />
              </div>
              <div class="form-group">
                <label>Bin / Silo Code *</label>
                <input type="text" [(ngModel)]="newBin.binCode" placeholder="e.g. CS-CHAMBER-03" class="form-input" />
              </div>
              <div class="form-group">
                <label>Storage Type *</label>
                <select [(ngModel)]="newBin.storageType" class="form-input">
                  <option [ngValue]="StorageType.ColdStorage">Cold Storage Chamber</option>
                  <option [ngValue]="StorageType.GrainSilo">Grain Silo (Aerated)</option>
                  <option [ngValue]="StorageType.ControlledAtmosphere">Controlled Atmosphere (CA)</option>
                  <option [ngValue]="StorageType.DryWarehouse">Dry Ambient Warehouse</option>
                </select>
              </div>
              <div class="form-group">
                <label>Capacity (Metric Tons) *</label>
                <input type="number" [(ngModel)]="newBin.capacityMT" class="form-input" />
              </div>
              <div class="form-group">
                <label>Target Temperature (°C) *</label>
                <input type="number" [(ngModel)]="newBin.targetTemperatureCelsius" step="0.5" class="form-input" />
              </div>
              <div class="form-group">
                <label>Target Humidity (% RH) *</label>
                <input type="number" [(ngModel)]="newBin.targetHumidityPercentage" step="0.5" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Facility Notes / Equipment Specs</label>
              <textarea [(ngModel)]="newBin.notes" rows="2" class="form-input" placeholder="Compressor model, refrigerant type, ventilation ports..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateBinModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveBin()">Save Storage Bin</button>
          </div>
        </div>
      </div>

      <!-- MODAL: LOG ENVIRONMENT -->
      <div *ngIf="showLogEnvModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Log Environmental Telemetry</h3>
            <button class="btn-close" (click)="showLogEnvModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Storage Bin *</label>
                <select [(ngModel)]="newEnvLog.storageBinId" class="form-input">
                  <option *ngFor="let b of bins()" [value]="b.id">{{ b.facilityName }} - {{ b.binCode }}</option>
                </select>
              </div>
              <div class="form-group">
                <label>Timestamp *</label>
                <input type="datetime-local" [(ngModel)]="newEnvLog.logTimestamp" class="form-input" />
              </div>
              <div class="form-group">
                <label>Recorded Temperature (°C) *</label>
                <input type="number" [(ngModel)]="newEnvLog.recordedTemperatureCelsius" step="0.1" class="form-input" />
              </div>
              <div class="form-group">
                <label>Recorded Humidity (% RH) *</label>
                <input type="number" [(ngModel)]="newEnvLog.recordedHumidityPercentage" step="0.1" class="form-input" />
              </div>
              <div class="form-group">
                <label>Condition Status *</label>
                <select [(ngModel)]="newEnvLog.conditionStatus" class="form-input">
                  <option [ngValue]="StorageCondition.Optimal">Optimal (Within Safe Thresholds)</option>
                  <option [ngValue]="StorageCondition.Warning">Warning (Minor Fluctuation)</option>
                  <option [ngValue]="StorageCondition.Critical">Critical (Exceeds Tolerance)</option>
                </select>
              </div>
            </div>
            <div class="form-group full-width">
              <label>Remarks / Action Taken</label>
              <textarea [(ngModel)]="newEnvLog.remarks" rows="2" class="form-input" placeholder="Defrost cycle active, door opened for loading..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showLogEnvModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveEnvLog()">Record Reading</button>
          </div>
        </div>
      </div>

      <!-- MODAL: ADJUST TARGETS -->
      <div *ngIf="showAdjustTargetsModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Adjust Targets: {{ activeBinAction?.binCode }}</h3>
            <button class="btn-close" (click)="showAdjustTargetsModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Target Temperature (°C) *</label>
                <input type="number" [(ngModel)]="targetReq.targetTemperatureCelsius" step="0.5" class="form-input" />
              </div>
              <div class="form-group">
                <label>Target Humidity (% RH) *</label>
                <input type="number" [(ngModel)]="targetReq.targetHumidityPercentage" step="0.5" class="form-input" />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showAdjustTargetsModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="submitAdjustTargets()">Update Targets</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .agriculture-container {
      padding: 1.5rem;
      max-width: 1400px;
      margin: 0 auto;
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
      gap: 1rem;
      flex-wrap: wrap;
    }
    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 1rem;
    }
    .module-icon {
      font-size: 2.2rem;
      background: rgba(6, 182, 212, 0.1);
      padding: 0.6rem;
      border-radius: 12px;
      border: 1px solid rgba(6, 182, 212, 0.2);
    }
    .page-title {
      font-size: 1.5rem;
      font-weight: 700;
      color: #0f172a;
      margin: 0;
    }
    .page-subtitle {
      font-size: 0.875rem;
      color: #64748b;
      margin: 0.2rem 0 0 0;
    }
    .header-actions {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
    }
    .stats-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }
    .stat-card {
      background: #ffffff;
      padding: 1.25rem;
      border-radius: 12px;
      border: 1px solid #e2e8f0;
      display: flex;
      flex-direction: column;
      box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
    }
    .stat-card.stat-success { border-left: 4px solid #10b981; }
    .stat-card.stat-info { border-left: 4px solid #06b6d4; }
    .stat-card.stat-primary { border-left: 4px solid #3b82f6; }
    .stat-card.stat-warning { border-left: 4px solid #f59e0b; }
    .stat-label {
      font-size: 0.8rem;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: #64748b;
    }
    .stat-value {
      font-size: 1.8rem;
      font-weight: 700;
      color: #0f172a;
      margin: 0.4rem 0 0.2rem 0;
    }
    .stat-desc {
      font-size: 0.75rem;
      color: #94a3b8;
    }
    .tabs-header {
      display: flex;
      gap: 0.5rem;
      border-bottom: 2px solid #e2e8f0;
      margin-bottom: 1.25rem;
      overflow-x: auto;
    }
    .tab-btn {
      padding: 0.75rem 1.25rem;
      background: none;
      border: none;
      border-bottom: 2px solid transparent;
      margin-bottom: -2px;
      font-size: 0.9rem;
      font-weight: 600;
      color: #64748b;
      cursor: pointer;
      transition: all 0.2s ease;
      white-space: nowrap;
    }
    .tab-btn:hover { color: #0f172a; }
    .tab-btn.active { color: #0891b2; border-bottom-color: #0891b2; }
    .filter-bar {
      display: flex;
      justify-content: space-between;
      gap: 1rem;
      margin-bottom: 1rem;
      flex-wrap: wrap;
    }
    .search-box {
      position: relative;
      flex: 1;
      min-width: 260px;
    }
    .search-icon {
      position: absolute;
      left: 0.75rem;
      top: 50%;
      transform: translateY(-50%);
      font-size: 0.875rem;
      opacity: 0.5;
    }
    .input-search {
      width: 100%;
      padding: 0.6rem 0.75rem 0.6rem 2.2rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.875rem;
    }
    .filter-pills { display: flex; gap: 0.4rem; }
    .filter-pill {
      padding: 0.4rem 0.8rem;
      border-radius: 20px;
      border: 1px solid #e2e8f0;
      background: #ffffff;
      font-size: 0.8rem;
      font-weight: 500;
      color: #475569;
      cursor: pointer;
    }
    .filter-pill.active {
      background: #0f172a;
      color: #ffffff;
      border-color: #0f172a;
    }
    .table-container {
      background: #ffffff;
      border-radius: 12px;
      border: 1px solid #e2e8f0;
      overflow-x: auto;
      box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
    }
    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.875rem;
    }
    .data-table th {
      background: #f8fafc;
      padding: 0.8rem 1rem;
      text-align: left;
      font-weight: 600;
      color: #475569;
      border-bottom: 1px solid #e2e8f0;
    }
    .data-table td {
      padding: 0.85rem 1rem;
      border-bottom: 1px solid #f1f5f9;
      color: #1e293b;
      vertical-align: middle;
    }
    .data-table tr:hover { background: #f8fafc; }
    .cell-main { display: flex; flex-direction: column; gap: 0.2rem; }
    .font-bold { font-weight: 600; }
    .text-primary { color: #0891b2; }
    .sub-text { font-size: 0.75rem; color: #64748b; }
    .status-badge {
      display: inline-block;
      padding: 0.25rem 0.6rem;
      border-radius: 9999px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-success { background: #dcfce7; color: #15803d; }
    .badge-info { background: #e0f2fe; color: #0369a1; }
    .badge-warning { background: #fef3c7; color: #b45309; }
    .badge-danger { background: #fee2e2; color: #b91c1c; }
    .badge-tag {
      font-size: 0.7rem;
      background: #f1f5f9;
      padding: 0.15rem 0.4rem;
      border-radius: 4px;
      color: #334155;
      width: fit-content;
      font-weight: 500;
    }
    .climate-targets {
      display: flex;
      flex-direction: column;
      gap: 0.2rem;
      font-size: 0.8rem;
      font-weight: 500;
    }
    .progress-cell {
      display: flex;
      flex-direction: column;
      gap: 0.3rem;
      min-width: 140px;
    }
    .progress-bar-bg {
      width: 100%;
      height: 6px;
      background: #e2e8f0;
      border-radius: 3px;
      overflow: hidden;
    }
    .progress-bar-fill {
      height: 100%;
      border-radius: 3px;
      transition: width 0.3s ease;
    }
    .fill-green { background: #16a34a; }
    .fill-amber { background: #f59e0b; }
    .fill-red { background: #ef4444; }
    .progress-label { font-size: 0.75rem; color: #64748b; }
    .empty-state { text-align: center; padding: 2.5rem; color: #94a3b8; }
    .action-buttons { display: flex; gap: 0.3rem; justify-content: flex-end; }
    .btn {
      padding: 0.55rem 1rem;
      border-radius: 8px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
      border: none;
      transition: all 0.2s ease;
    }
    .btn-primary { background: #0891b2; color: #ffffff; }
    .btn-primary:hover { background: #0e7490; }
    .btn-secondary { background: #f1f5f9; color: #0f172a; border: 1px solid #cbd5e1; }
    .btn-secondary:hover { background: #e2e8f0; }
    .btn-outline { background: #ffffff; border: 1px solid #cbd5e1; color: #334155; }
    .btn-outline:hover { background: #f8fafc; }
    .btn-sm { padding: 0.3rem 0.6rem; font-size: 0.75rem; }
    .text-right { text-align: right; }
    .text-warning { color: #d97706; }

    /* Modal styles */
    .modal-backdrop {
      position: fixed;
      top: 0; left: 0; right: 0; bottom: 0;
      background: rgba(15, 23, 42, 0.6);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      backdrop-filter: blur(4px);
    }
    .modal-card {
      background: #ffffff;
      border-radius: 14px;
      width: 100%;
      max-width: 680px;
      max-height: 90vh;
      overflow-y: auto;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
    }
    .modal-header {
      padding: 1.25rem 1.5rem;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .modal-header h3 { margin: 0; font-size: 1.15rem; color: #0f172a; }
    .btn-close { background: none; border: none; font-size: 1.1rem; cursor: pointer; color: #94a3b8; }
    .modal-body { padding: 1.25rem 1.5rem; }
    .form-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 1rem;
    }
    .form-group { display: flex; flex-direction: column; gap: 0.35rem; }
    .form-group.full-width { grid-column: span 2; margin-top: 0.5rem; }
    .form-group label { font-size: 0.8rem; font-weight: 600; color: #334155; }
    .form-input {
      padding: 0.55rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.875rem;
    }
    .modal-footer {
      padding: 1rem 1.5rem;
      border-top: 1px solid #e2e8f0;
      display: flex;
      justify-content: flex-end;
      gap: 0.5rem;
    }
  `]
})
export class ColdStorageComponent implements OnInit {
  private readonly agriService = inject(AgricultureService);
  private readonly toastService = inject(ToastService);

  readonly StorageType = StorageType;
  readonly StorageCondition = StorageCondition;

  activeTab: 'bins' | 'logs' = 'bins';

  // Signals
  bins = signal<StorageBinDto[]>([]);
  envLogs = signal<StorageEnvironmentalLogDto[]>([]);

  // Search & Filter
  binSearch = '';
  binTypeFilter: StorageType | null = null;
  activeBinAction: StorageBinDto | null = null;

  // Modals
  showCreateBinModal = false;
  showLogEnvModal = false;
  showAdjustTargetsModal = false;

  // Forms
  newBin: CreateStorageBinRequest = {
    facilityName: '',
    binCode: '',
    storageType: StorageType.ColdStorage,
    capacityMT: 500,
    targetTemperatureCelsius: 4.0,
    targetHumidityPercentage: 85.0
  };

  newEnvLog: LogStorageEnvironmentRequest = {
    storageBinId: '',
    logTimestamp: new Date().toISOString().substring(0, 16),
    recordedTemperatureCelsius: 4.2,
    recordedHumidityPercentage: 84.0,
    conditionStatus: StorageCondition.Optimal
  };

  targetReq: UpdateStorageTargetsRequest = {
    targetTemperatureCelsius: 4.0,
    targetHumidityPercentage: 85.0
  };

  ngOnInit(): void {
    this.loadAllData();
  }

  loadAllData(): void {
    this.loadBins();
    this.loadEnvLogs();
  }

  loadBins(): void {
    this.agriService.getStorageBins().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.bins.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load storage bins.')
    });
  }

  loadEnvLogs(): void {
    this.agriService.getEnvironmentalLogs().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.envLogs.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load telemetry logs.')
    });
  }

  filteredBins(): StorageBinDto[] {
    return this.bins().filter(b => {
      const matchSearch =
        !this.binSearch ||
        b.binCode.toLowerCase().includes(this.binSearch.toLowerCase()) ||
        b.facilityName.toLowerCase().includes(this.binSearch.toLowerCase());

      const matchType = this.binTypeFilter === null || b.storageType === this.binTypeFilter;

      return matchSearch && matchType;
    });
  }

  // Metrics
  getTotalCapacityMT(): number {
    return this.bins().reduce((acc, curr) => acc + curr.capacityMT, 0);
  }

  getTotalUtilizationMT(): number {
    return this.bins().reduce((acc, curr) => acc + curr.currentUtilizationMT, 0);
  }

  getTotalAvailableMT(): number {
    return this.bins().reduce((acc, curr) => acc + curr.availableCapacityMT, 0);
  }

  getOverallOccupancyPercentage(): number {
    const total = this.getTotalCapacityMT();
    if (total === 0) return 0;
    return (this.getTotalUtilizationMT() / total) * 100;
  }

  getColdStorageCount(): number {
    return this.bins().filter(b => b.storageType === StorageType.ColdStorage || b.storageType === StorageType.ControlledAtmosphere).length;
  }

  getCriticalTelemetryCount(): number {
    return this.envLogs().filter(l => l.conditionStatus === StorageCondition.Critical || l.conditionStatus === StorageCondition.Warning).length;
  }

  // Modals Openers
  openCreateBinModal(): void {
    this.newBin = {
      facilityName: '',
      binCode: '',
      storageType: StorageType.ColdStorage,
      capacityMT: 500,
      targetTemperatureCelsius: 4.0,
      targetHumidityPercentage: 85.0
    };
    this.showCreateBinModal = true;
  }

  openLogEnvironmentModal(): void {
    const defaultBin = this.bins()[0];
    this.newEnvLog = {
      storageBinId: defaultBin?.id || '',
      logTimestamp: new Date().toISOString().substring(0, 16),
      recordedTemperatureCelsius: defaultBin?.targetTemperatureCelsius || 4.0,
      recordedHumidityPercentage: defaultBin?.targetHumidityPercentage || 85.0,
      conditionStatus: StorageCondition.Optimal
    };
    this.showLogEnvModal = true;
  }

  openAdjustTargetsModal(bin: StorageBinDto): void {
    this.activeBinAction = bin;
    this.targetReq = {
      targetTemperatureCelsius: bin.targetTemperatureCelsius,
      targetHumidityPercentage: bin.targetHumidityPercentage
    };
    this.showAdjustTargetsModal = true;
  }

  // Saves
  saveBin(): void {
    if (!this.newBin.facilityName || !this.newBin.binCode || !this.newBin.capacityMT) {
      this.toastService.warning('Facility name, bin code, and capacity are required.');
      return;
    }
    this.agriService.createStorageBin(this.newBin).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Storage bin registered successfully.');
          this.showCreateBinModal = false;
          this.loadBins();
        }
      },
      error: err => this.toastService.error('Failed to create storage bin.')
    });
  }

  saveEnvLog(): void {
    if (!this.newEnvLog.storageBinId) {
      this.toastService.warning('Please select a storage bin.');
      return;
    }
    this.agriService.logEnvironment(this.newEnvLog).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Environmental telemetry logged.');
          this.showLogEnvModal = false;
          this.loadEnvLogs();
        }
      },
      error: err => this.toastService.error('Failed to log environment telemetry.')
    });
  }

  submitAdjustTargets(): void {
    if (!this.activeBinAction) return;
    this.agriService.updateTargets(this.activeBinAction.id, this.targetReq).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Storage environmental targets updated.');
          this.showAdjustTargetsModal = false;
          this.loadBins();
        }
      },
      error: err => this.toastService.error('Failed to update targets.')
    });
  }

  setOperational(id: string, isOperational: boolean): void {
    this.agriService.setStorageBinStatus(id, isOperational).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success(`Storage bin ${isOperational ? 'activated' : 'paused'}.`);
          this.loadBins();
        }
      },
      error: err => this.toastService.error('Failed to update bin status.')
    });
  }

  // Display Helpers
  getStorageTypeName(type: StorageType): string {
    switch (type) {
      case StorageType.ColdStorage: return 'Cold Storage';
      case StorageType.GrainSilo: return 'Grain Silo';
      case StorageType.ControlledAtmosphere: return 'Controlled Atmosphere';
      case StorageType.DryWarehouse: return 'Dry Warehouse';
      default: return 'Storage';
    }
  }

  getStorageTypeBadgeClass(type: StorageType): string {
    switch (type) {
      case StorageType.ColdStorage: return 'badge-info';
      case StorageType.GrainSilo: return 'badge-success';
      case StorageType.ControlledAtmosphere: return 'badge-tag';
      default: return '';
    }
  }

  getConditionStatusName(cond: StorageCondition): string {
    switch (cond) {
      case StorageCondition.Optimal: return 'Optimal';
      case StorageCondition.Warning: return 'Warning';
      case StorageCondition.Critical: return 'Critical';
      default: return 'Optimal';
    }
  }

  getConditionStatusClass(cond: StorageCondition): string {
    switch (cond) {
      case StorageCondition.Optimal: return 'badge-success';
      case StorageCondition.Warning: return 'badge-warning';
      case StorageCondition.Critical: return 'badge-danger';
      default: return '';
    }
  }

  getUtilizationClass(current: number, capacity: number): string {
    if (capacity === 0) return 'fill-green';
    const pct = (current / capacity) * 100;
    if (pct >= 90) return 'fill-red';
    if (pct >= 70) return 'fill-amber';
    return 'fill-green';
  }
}
