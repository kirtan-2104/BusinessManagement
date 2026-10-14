import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ManufacturingService } from '../../core/services/manufacturing.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ToastService } from '../../core/services/toast.service';
import {
  Bom,
  BomItem,
  BomStatus,
  CreateBomRequest,
  CreateBomItemRequest
} from '../../core/models/manufacturing.models';
import { Product } from '../../core/models/master-data.models';

interface BomItemFormLine {
  rawMaterialProductId: string;
  quantityPerBatch: number;
  unitCode: string;
  scrapPercent: number;
  estimatedUnitCost: number;
}

@Component({
  selector: 'app-bom-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="manufacturing-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">⚙️</span>
            <div>
              <h1 class="page-title">Bills of Materials (BOM)</h1>
              <p class="page-subtitle">Formulations, recipe costing, raw material scrap rates & batch standards</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadBoms()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-primary" (click)="openCreateModal()">
            <span class="icon">➕</span> Create New BOM
          </button>
        </div>
      </header>

      <!-- STATS SUMMARY -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total BOMs</span>
          <span class="stat-value">{{ boms().length }}</span>
          <span class="stat-desc">Engineered recipes</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Active Formulations</span>
          <span class="stat-value">{{ getActiveBomCount() }}</span>
          <span class="stat-desc">Ready for shop-floor runs</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Draft BOMs</span>
          <span class="stat-value">{{ getDraftBomCount() }}</span>
          <span class="stat-desc">In engineering / review</span>
        </div>
        <div class="stat-card stat-muted">
          <span class="stat-label">Deprecated</span>
          <span class="stat-value">{{ getDeprecatedBomCount() }}</span>
          <span class="stat-desc">Obsolete revisions</span>
        </div>
      </div>

      <!-- FILTER & SEARCH -->
      <div class="filter-bar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="input-search"
            placeholder="Search by BOM code, product name..."
            [(ngModel)]="searchQuery" />
        </div>

        <div class="filter-status">
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === null"
            (click)="selectedStatusFilter = null">
            All ({{ boms().length }})
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === BomStatus.Active"
            (click)="selectedStatusFilter = BomStatus.Active">
            Active
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === BomStatus.Draft"
            (click)="selectedStatusFilter = BomStatus.Draft">
            Draft
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === BomStatus.Deprecated"
            (click)="selectedStatusFilter = BomStatus.Deprecated">
            Deprecated
          </button>
        </div>
      </div>

      <!-- BOM LIST CARDS -->
      <div class="bom-list" *ngIf="filteredBoms().length > 0; else noBoms">
        <div class="bom-card" *ngFor="let bom of filteredBoms()">
          <div class="bom-card-header">
            <div class="bom-title-group">
              <span class="bom-code">{{ bom.bomCode }}</span>
              <h3 class="bom-name">{{ bom.name }}</h3>
              <span class="product-badge">
                🎯 Produces: <strong>{{ bom.finishedGoodProductName }}</strong> ({{ bom.finishedGoodProductCode }})
              </span>
            </div>

            <div class="bom-status-actions">
              <span [class]="'badge ' + getStatusClass(bom.status)">
                {{ getStatusLabel(bom.status) }}
              </span>

              <div class="action-buttons">
                <button
                  *ngIf="bom.status === BomStatus.Draft"
                  class="btn btn-sm btn-success"
                  (click)="activateBom(bom.id)"
                  [disabled]="isProcessing()">
                  ✓ Activate
                </button>
                <button
                  *ngIf="bom.status === BomStatus.Active"
                  class="btn btn-sm btn-warning"
                  (click)="deprecateBom(bom.id)"
                  [disabled]="isProcessing()">
                  ⚠️ Deprecate
                </button>
                <button
                  class="btn btn-sm btn-outline"
                  (click)="toggleExpand(bom.id)">
                  {{ isExpanded(bom.id) ? 'Collapse' : 'Inspect Components' }}
                </button>
              </div>
            </div>
          </div>

          <!-- COSTING METRICS -->
          <div class="costing-grid">
            <div class="metric-box">
              <span class="m-label">Batch Output</span>
              <span class="m-value">{{ bom.outputQuantity }} {{ bom.unitCode }}</span>
            </div>
            <div class="metric-box">
              <span class="m-label">Batch Labor</span>
              <span class="m-value">\${{ bom.laborCostPerBatch | number:'1.2-2' }}</span>
            </div>
            <div class="metric-box">
              <span class="m-label">Batch Overhead</span>
              <span class="m-value">\${{ bom.overheadCostPerBatch | number:'1.2-2' }}</span>
            </div>
            <div class="metric-box highlight">
              <span class="m-label">Total Batch Cost</span>
              <span class="m-value">\${{ bom.totalBatchCost | number:'1.2-2' }}</span>
            </div>
            <div class="metric-box primary">
              <span class="m-label">Standard Unit Cost</span>
              <span class="m-value bold">\${{ bom.unitCost | number:'1.2-2' }}</span>
            </div>
          </div>

          <!-- COMPONENT TREE (EXPANDABLE) -->
          <div class="components-panel" *ngIf="isExpanded(bom.id)">
            <h4 class="components-heading">
              📦 Ingredients & Bill of Material Items ({{ bom.items.length }} components)
            </h4>

            <div class="table-responsive">
              <table class="bom-table">
                <thead>
                  <tr>
                    <th>Component Product</th>
                    <th>Code</th>
                    <th>Qty / Batch</th>
                    <th>Scrap %</th>
                    <th>Effective Qty</th>
                    <th>Est. Unit Cost</th>
                    <th>Line Cost</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of bom.items">
                    <td class="bold">{{ item.rawMaterialProductName }}</td>
                    <td><code>{{ item.rawMaterialProductCode }}</code></td>
                    <td>{{ item.quantityPerBatch }} {{ item.unitCode }}</td>
                    <td>
                      <span [class.scrap-alert]="item.scrapPercent > 0">
                        {{ item.scrapPercent }}%
                      </span>
                    </td>
                    <td class="bold">{{ item.effectiveQuantityPerBatch | number:'1.2-4' }} {{ item.unitCode }}</td>
                    <td>\${{ item.estimatedUnitCost | number:'1.2-2' }}</td>
                    <td class="bold text-success">\${{ item.lineCost | number:'1.2-2' }}</td>
                  </tr>
                </tbody>
              </table>
            </div>

            <p class="bom-notes" *ngIf="bom.notes">
              <strong>Notes:</strong> {{ bom.notes }}
            </p>
          </div>
        </div>
      </div>

      <ng-template #noBoms>
        <div class="empty-state">
          <span class="empty-icon">📋</span>
          <h3>No Bills of Materials Found</h3>
          <p>Create your first BOM to start defining manufacturing recipes, standard scrap rates, and labor allocations.</p>
          <button class="btn btn-primary" (click)="openCreateModal()">
            ➕ Create Bill of Materials
          </button>
        </div>
      </ng-template>

      <!-- CREATE BOM MODAL -->
      <div class="modal-backdrop" *ngIf="showCreateModal">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <h3>⚙️ Create Bill of Materials</h3>
            <button class="btn-close" (click)="closeCreateModal()">✕</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group col-span-2">
                <label>Finished Good Product *</label>
                <select class="form-control" [(ngModel)]="newBom.finishedGoodProductId">
                  <option value="">-- Select Finished Product to Manufacture --</option>
                  <option *ngFor="let p of products()" [value]="p.id">
                    {{ p.name }} ({{ p.code }})
                  </option>
                </select>
              </div>

              <div class="form-group">
                <label>BOM Code *</label>
                <input
                  type="text"
                  class="form-control"
                  placeholder="e.g. BOM-PROD-V1"
                  [(ngModel)]="newBom.bomCode" />
              </div>

              <div class="form-group">
                <label>Recipe / BOM Name *</label>
                <input
                  type="text"
                  class="form-control"
                  placeholder="e.g. Standard Production Assembly"
                  [(ngModel)]="newBom.name" />
              </div>

              <div class="form-group">
                <label>Output Quantity (Batch Size) *</label>
                <input
                  type="number"
                  min="0.01"
                  step="1"
                  class="form-control"
                  [(ngModel)]="newBom.outputQuantity" />
              </div>

              <div class="form-group">
                <label>Unit of Measure *</label>
                <input
                  type="text"
                  class="form-control"
                  placeholder="e.g. PCS, BOX, KG"
                  [(ngModel)]="newBom.unitCode" />
              </div>

              <div class="form-group">
                <label>Labor Cost Per Batch ($)</label>
                <input
                  type="number"
                  min="0"
                  step="0.01"
                  class="form-control"
                  [(ngModel)]="newBom.laborCostPerBatch" />
              </div>

              <div class="form-group">
                <label>Overhead Cost Per Batch ($)</label>
                <input
                  type="number"
                  min="0"
                  step="0.01"
                  class="form-control"
                  [(ngModel)]="newBom.overheadCostPerBatch" />
              </div>
            </div>

            <!-- DYNAMIC RAW MATERIAL ITEMS -->
            <div class="items-section">
              <div class="items-header">
                <h4>Raw Materials & Components</h4>
                <button class="btn btn-sm btn-secondary" (click)="addItemLine()">
                  ➕ Add Material Component
                </button>
              </div>

              <div class="item-lines-list">
                <div class="item-line-row" *ngFor="let line of formItems; let i = index">
                  <div class="form-group line-product">
                    <label>Material</label>
                    <select class="form-control" [(ngModel)]="line.rawMaterialProductId">
                      <option value="">-- Raw Material --</option>
                      <option *ngFor="let p of products()" [value]="p.id">
                        {{ p.name }} ({{ p.code }})
                      </option>
                    </select>
                  </div>

                  <div class="form-group line-sm">
                    <label>Qty / Batch</label>
                    <input type="number" min="0.001" step="0.1" class="form-control" [(ngModel)]="line.quantityPerBatch" />
                  </div>

                  <div class="form-group line-xs">
                    <label>Unit</label>
                    <input type="text" class="form-control" [(ngModel)]="line.unitCode" />
                  </div>

                  <div class="form-group line-sm">
                    <label>Scrap %</label>
                    <input type="number" min="0" max="100" class="form-control" [(ngModel)]="line.scrapPercent" />
                  </div>

                  <div class="form-group line-sm">
                    <label>Est Cost ($)</label>
                    <input type="number" min="0" step="0.01" class="form-control" [(ngModel)]="line.estimatedUnitCost" />
                  </div>

                  <div class="form-group line-preview">
                    <label>Line Subtotal</label>
                    <span class="preview-val">\${{ calculateLineCost(line) | number:'1.2-2' }}</span>
                  </div>

                  <button
                    class="btn btn-danger btn-icon"
                    (click)="removeItemLine(i)"
                    [disabled]="formItems.length === 1">
                    🗑️
                  </button>
                </div>
              </div>
            </div>

            <!-- LIVE COST SUMMARY PREVIEW -->
            <div class="live-summary">
              <div class="summary-chip">
                <span>Material Cost:</span>
                <strong>\${{ getPreviewMaterialTotal() | number:'1.2-2' }}</strong>
              </div>
              <div class="summary-chip">
                <span>Labor + Overhead:</span>
                <strong>\${{ (newBom.laborCostPerBatch + newBom.overheadCostPerBatch) | number:'1.2-2' }}</strong>
              </div>
              <div class="summary-chip highlight">
                <span>Batch Total:</span>
                <strong>\${{ getPreviewBatchTotal() | number:'1.2-2' }}</strong>
              </div>
              <div class="summary-chip primary">
                <span>Est. Standard Cost / Unit:</span>
                <strong>\${{ getPreviewUnitStandardCost() | number:'1.2-2' }}</strong>
              </div>
            </div>

            <div class="form-group mt-3">
              <label>Engineering Notes / Revisions</label>
              <textarea
                class="form-control"
                rows="2"
                placeholder="Optional assembly instructions or specification notes..."
                [(ngModel)]="newBom.notes"></textarea>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateModal()">Cancel</button>
            <button
              class="btn btn-primary"
              (click)="saveBom()"
              [disabled]="isSaving || !isFormValid()">
              <span *ngIf="isSaving">Saving...</span>
              <span *ngIf="!isSaving">Save BOM (Draft)</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .manufacturing-container {
      padding: 24px;
      max-width: 1400px;
      margin: 0 auto;
      font-family: inherit;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 24px;
    }

    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 16px;
    }

    .module-icon {
      font-size: 32px;
      background: rgba(99, 102, 241, 0.1);
      border-radius: 12px;
      padding: 10px;
    }

    .page-title {
      font-size: 24px;
      font-weight: 700;
      color: var(--text-primary, #0f172a);
      margin: 0;
    }

    .page-subtitle {
      font-size: 14px;
      color: var(--text-secondary, #64748b);
      margin: 4px 0 0 0;
    }

    .header-actions {
      display: flex;
      gap: 12px;
    }

    /* Stats Grid */
    .stats-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 16px;
      margin-bottom: 24px;
    }

    .stat-card {
      background: var(--surface-card, #ffffff);
      border: 1px solid var(--border-color, #e2e8f0);
      border-radius: 12px;
      padding: 16px 20px;
      display: flex;
      flex-direction: column;
      box-shadow: 0 1px 3px rgba(0,0,0,0.05);
    }

    .stat-label {
      font-size: 13px;
      font-weight: 500;
      color: var(--text-secondary, #64748b);
    }

    .stat-value {
      font-size: 26px;
      font-weight: 700;
      color: var(--text-primary, #0f172a);
      margin: 6px 0;
    }

    .stat-desc {
      font-size: 12px;
      color: var(--text-muted, #94a3b8);
    }

    .stat-success .stat-value { color: #10b981; }
    .stat-info .stat-value { color: #3b82f6; }

    /* Filters */
    .filter-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 20px;
      gap: 16px;
      flex-wrap: wrap;
    }

    .search-box {
      position: relative;
      flex: 1;
      max-width: 450px;
    }

    .search-icon {
      position: absolute;
      left: 12px;
      top: 50%;
      transform: translateY(-50%);
      font-size: 14px;
      color: #94a3b8;
    }

    .input-search {
      width: 100%;
      padding: 10px 12px 10px 36px;
      border: 1px solid var(--border-color, #cbd5e1);
      border-radius: 8px;
      font-size: 14px;
      outline: none;
    }

    .filter-status {
      display: flex;
      gap: 8px;
    }

    .filter-pill {
      background: var(--surface-card, #f8fafc);
      border: 1px solid var(--border-color, #e2e8f0);
      border-radius: 20px;
      padding: 6px 14px;
      font-size: 13px;
      cursor: pointer;
      color: #64748b;
      font-weight: 500;
      transition: all 0.2s ease;
    }

    .filter-pill.active {
      background: #4f46e5;
      color: #ffffff;
      border-color: #4f46e5;
    }

    /* BOM Cards */
    .bom-list {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }

    .bom-card {
      background: var(--surface-card, #ffffff);
      border: 1px solid var(--border-color, #e2e8f0);
      border-radius: 12px;
      padding: 20px;
      box-shadow: 0 1px 3px rgba(0,0,0,0.05);
      transition: box-shadow 0.2s ease;
    }

    .bom-card:hover {
      box-shadow: 0 4px 12px rgba(0,0,0,0.08);
    }

    .bom-card-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      margin-bottom: 16px;
      flex-wrap: wrap;
      gap: 12px;
    }

    .bom-title-group {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .bom-code {
      font-size: 12px;
      font-weight: 700;
      color: #6366f1;
      text-transform: uppercase;
      letter-spacing: 0.5px;
    }

    .bom-name {
      font-size: 18px;
      font-weight: 700;
      color: var(--text-primary, #0f172a);
      margin: 0;
    }

    .product-badge {
      font-size: 13px;
      color: #475569;
      background: #f1f5f9;
      padding: 4px 10px;
      border-radius: 6px;
      width: fit-content;
      margin-top: 4px;
    }

    .bom-status-actions {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .action-buttons {
      display: flex;
      gap: 8px;
    }

    .badge {
      padding: 4px 10px;
      border-radius: 12px;
      font-size: 12px;
      font-weight: 600;
    }

    .badge-success { background: #dcfce7; color: #15803d; }
    .badge-draft { background: #fef3c7; color: #b45309; }
    .badge-deprecated { background: #fee2e2; color: #b91c1c; }

    /* Costing Grid */
    .costing-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
      gap: 12px;
      background: #f8fafc;
      padding: 12px 16px;
      border-radius: 8px;
      margin-bottom: 12px;
    }

    .metric-box {
      display: flex;
      flex-direction: column;
    }

    .m-label {
      font-size: 11px;
      color: #64748b;
      text-transform: uppercase;
      font-weight: 600;
    }

    .m-value {
      font-size: 15px;
      font-weight: 600;
      color: #1e293b;
      margin-top: 2px;
    }

    .metric-box.highlight .m-value { color: #6366f1; font-weight: 700; }
    .metric-box.primary .m-value { color: #059669; font-weight: 700; font-size: 16px; }

    /* Expandable Components */
    .components-panel {
      margin-top: 16px;
      padding-top: 16px;
      border-top: 1px solid #e2e8f0;
    }

    .components-heading {
      font-size: 14px;
      font-weight: 600;
      color: #334155;
      margin-bottom: 12px;
    }

    .bom-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 13px;
    }

    .bom-table th {
      text-align: left;
      padding: 8px 12px;
      background: #f1f5f9;
      color: #475569;
      font-weight: 600;
      border-bottom: 1px solid #cbd5e1;
    }

    .bom-table td {
      padding: 10px 12px;
      border-bottom: 1px solid #e2e8f0;
      color: #334155;
    }

    .scrap-alert {
      color: #d97706;
      font-weight: 600;
    }

    .bom-notes {
      font-size: 13px;
      color: #64748b;
      margin-top: 12px;
      font-style: italic;
    }

    /* Buttons */
    .btn {
      padding: 8px 16px;
      border-radius: 8px;
      font-size: 14px;
      font-weight: 500;
      border: none;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      transition: all 0.2s;
    }

    .btn:disabled { opacity: 0.6; cursor: not-allowed; }
    .btn-sm { padding: 5px 10px; font-size: 12px; }
    .btn-primary { background: #4f46e5; color: #ffffff; }
    .btn-primary:hover:not(:disabled) { background: #4338ca; }
    .btn-secondary { background: #f1f5f9; color: #334155; }
    .btn-secondary:hover:not(:disabled) { background: #e2e8f0; }
    .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #475569; }
    .btn-outline:hover:not(:disabled) { background: #f8fafc; }
    .btn-success { background: #10b981; color: #ffffff; }
    .btn-success:hover:not(:disabled) { background: #059669; }
    .btn-warning { background: #f59e0b; color: #ffffff; }
    .btn-danger { background: #ef4444; color: #ffffff; }
    .btn-icon { padding: 6px 10px; }

    /* Modal */
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.6);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 20px;
    }

    .modal-card {
      background: #ffffff;
      border-radius: 14px;
      width: 100%;
      max-width: 900px;
      max-height: 90vh;
      display: flex;
      flex-direction: column;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
    }

    .modal-header {
      padding: 16px 24px;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .btn-close {
      background: none;
      border: none;
      font-size: 18px;
      cursor: pointer;
      color: #94a3b8;
    }

    .modal-body {
      padding: 20px 24px;
      overflow-y: auto;
    }

    .modal-footer {
      padding: 16px 24px;
      border-top: 1px solid #e2e8f0;
      display: flex;
      justify-content: flex-end;
      gap: 12px;
    }

    .form-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 14px;
      margin-bottom: 20px;
    }

    .col-span-2 { grid-column: span 2; }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .form-group label {
      font-size: 12px;
      font-weight: 600;
      color: #475569;
    }

    .form-control {
      padding: 8px 12px;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      font-size: 13px;
      outline: none;
    }

    /* Items Section */
    .items-section {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 16px;
      margin-bottom: 16px;
    }

    .items-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 12px;
    }

    .item-lines-list {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }

    .item-line-row {
      display: flex;
      gap: 8px;
      align-items: flex-end;
    }

    .line-product { flex: 3; }
    .line-sm { flex: 1.2; }
    .line-xs { flex: 1; }
    .line-preview { flex: 1.5; }
    .preview-val {
      font-size: 13px;
      font-weight: 700;
      color: #059669;
      padding: 8px 0;
      display: block;
    }

    /* Live Summary */
    .live-summary {
      display: flex;
      gap: 12px;
      background: #eef2ff;
      border: 1px solid #c7d2fe;
      border-radius: 8px;
      padding: 12px 16px;
      flex-wrap: wrap;
    }

    .summary-chip {
      display: flex;
      gap: 6px;
      font-size: 13px;
      color: #3730a3;
    }

    .summary-chip.highlight strong { color: #4338ca; }
    .summary-chip.primary strong { color: #047857; font-size: 14px; }

    .empty-state {
      text-align: center;
      padding: 60px 20px;
      background: #ffffff;
      border: 1px dashed #cbd5e1;
      border-radius: 12px;
    }

    .empty-icon { font-size: 48px; display: block; margin-bottom: 12px; }
    .bold { font-weight: 600; }
    .text-success { color: #10b981; }
  `]
})
export class BomManagementComponent implements OnInit {
  private readonly manufacturingService = inject(ManufacturingService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly toast = inject(ToastService);

  readonly BomStatus = BomStatus;

  boms = signal<Bom[]>([]);
  products = signal<Product[]>([]);
  expandedBoms = signal<Set<string>>(new Set());
  isProcessing = signal<boolean>(false);

  searchQuery = '';
  selectedStatusFilter: BomStatus | null = null;

  showCreateModal = false;
  isSaving = false;

  newBom: {
    finishedGoodProductId: string;
    bomCode: string;
    name: string;
    outputQuantity: number;
    unitCode: string;
    laborCostPerBatch: number;
    overheadCostPerBatch: number;
    notes: string;
  } = {
    finishedGoodProductId: '',
    bomCode: '',
    name: '',
    outputQuantity: 1,
    unitCode: 'PCS',
    laborCostPerBatch: 0,
    overheadCostPerBatch: 0,
    notes: ''
  };

  formItems: BomItemFormLine[] = [];

  ngOnInit(): void {
    this.loadBoms();
    this.loadProducts();
  }

  loadBoms(): void {
    this.manufacturingService.getBoms().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.boms.set(res.data);
        }
      },
      error: () => this.toast.showError('Failed to load Bills of Materials.')
    });
  }

  loadProducts(): void {
    this.masterDataService.getProducts(undefined, undefined, undefined, true, 1, 100).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.products.set(res.data);
        }
      }
    });
  }

  filteredBoms(): Bom[] {
    return this.boms().filter(b => {
      const matchesSearch = !this.searchQuery ||
        b.bomCode.toLowerCase().includes(this.searchQuery.toLowerCase()) ||
        b.name.toLowerCase().includes(this.searchQuery.toLowerCase()) ||
        b.finishedGoodProductName.toLowerCase().includes(this.searchQuery.toLowerCase());

      const matchesStatus = this.selectedStatusFilter === null || b.status === this.selectedStatusFilter;
      return matchesSearch && matchesStatus;
    });
  }

  getActiveBomCount(): number {
    return this.boms().filter(b => b.status === BomStatus.Active).length;
  }

  getDraftBomCount(): number {
    return this.boms().filter(b => b.status === BomStatus.Draft).length;
  }

  getDeprecatedBomCount(): number {
    return this.boms().filter(b => b.status === BomStatus.Deprecated).length;
  }

  getStatusClass(status: BomStatus): string {
    switch (status) {
      case BomStatus.Active: return 'badge-success';
      case BomStatus.Draft: return 'badge-draft';
      case BomStatus.Deprecated: return 'badge-deprecated';
      default: return '';
    }
  }

  getStatusLabel(status: BomStatus): string {
    switch (status) {
      case BomStatus.Active: return 'Active';
      case BomStatus.Draft: return 'Draft';
      case BomStatus.Deprecated: return 'Deprecated';
      default: return 'Unknown';
    }
  }

  toggleExpand(bomId: string): void {
    const current = new Set(this.expandedBoms());
    if (current.has(bomId)) {
      current.delete(bomId);
    } else {
      current.add(bomId);
    }
    this.expandedBoms.set(current);
  }

  isExpanded(bomId: string): boolean {
    return this.expandedBoms().has(bomId);
  }

  activateBom(id: string): void {
    this.isProcessing.set(true);
    this.manufacturingService.activateBom(id).subscribe({
      next: (res) => {
        this.isProcessing.set(false);
        if (res.success) {
          this.toast.showSuccess('Bill of Materials activated successfully!');
          this.loadBoms();
        }
      },
      error: (err) => {
        this.isProcessing.set(false);
        this.toast.showError(err.error?.message || 'Failed to activate BOM.');
      }
    });
  }

  deprecateBom(id: string): void {
    this.isProcessing.set(true);
    this.manufacturingService.deprecateBom(id).subscribe({
      next: (res) => {
        this.isProcessing.set(false);
        if (res.success) {
          this.toast.showSuccess('Bill of Materials deprecated.');
          this.loadBoms();
        }
      },
      error: (err) => {
        this.isProcessing.set(false);
        this.toast.showError(err.error?.message || 'Failed to deprecate BOM.');
      }
    });
  }

  openCreateModal(): void {
    this.newBom = {
      finishedGoodProductId: '',
      bomCode: `BOM-${new Date().getFullYear()}-${Math.floor(1000 + Math.random() * 9000)}`,
      name: '',
      outputQuantity: 1,
      unitCode: 'PCS',
      laborCostPerBatch: 0,
      overheadCostPerBatch: 0,
      notes: ''
    };
    this.formItems = [
      { rawMaterialProductId: '', quantityPerBatch: 1, unitCode: 'PCS', scrapPercent: 0, estimatedUnitCost: 0 }
    ];
    this.showCreateModal = true;
  }

  closeCreateModal(): void {
    this.showCreateModal = false;
  }

  addItemLine(): void {
    this.formItems.push({
      rawMaterialProductId: '',
      quantityPerBatch: 1,
      unitCode: 'PCS',
      scrapPercent: 0,
      estimatedUnitCost: 0
    });
  }

  removeItemLine(index: number): void {
    if (this.formItems.length > 1) {
      this.formItems.splice(index, 1);
    }
  }

  calculateLineCost(line: BomItemFormLine): number {
    const scrapMultiplier = 1 + (line.scrapPercent || 0) / 100;
    const effectiveQty = (line.quantityPerBatch || 0) * scrapMultiplier;
    return effectiveQty * (line.estimatedUnitCost || 0);
  }

  getPreviewMaterialTotal(): number {
    return this.formItems.reduce((acc, line) => acc + this.calculateLineCost(line), 0);
  }

  getPreviewBatchTotal(): number {
    return this.getPreviewMaterialTotal() +
      (Number(this.newBom.laborCostPerBatch) || 0) +
      (Number(this.newBom.overheadCostPerBatch) || 0);
  }

  getPreviewUnitStandardCost(): number {
    const qty = Number(this.newBom.outputQuantity) || 1;
    return qty > 0 ? this.getPreviewBatchTotal() / qty : 0;
  }

  isFormValid(): boolean {
    return (
      !!this.newBom.finishedGoodProductId &&
      !!this.newBom.bomCode.trim() &&
      !!this.newBom.name.trim() &&
      this.newBom.outputQuantity > 0 &&
      this.formItems.length > 0 &&
      this.formItems.every(i => !!i.rawMaterialProductId && i.quantityPerBatch > 0)
    );
  }

  saveBom(): void {
    if (!this.isFormValid()) return;

    this.isSaving = true;
    const request: CreateBomRequest = {
      finishedGoodProductId: this.newBom.finishedGoodProductId,
      bomCode: this.newBom.bomCode.trim(),
      name: this.newBom.name.trim(),
      outputQuantity: Number(this.newBom.outputQuantity),
      unitCode: this.newBom.unitCode.trim() || 'PCS',
      laborCostPerBatch: Number(this.newBom.laborCostPerBatch) || 0,
      overheadCostPerBatch: Number(this.newBom.overheadCostPerBatch) || 0,
      notes: this.newBom.notes ? this.newBom.notes.trim() : undefined,
      items: this.formItems.map(i => ({
        rawMaterialProductId: i.rawMaterialProductId,
        quantityPerBatch: Number(i.quantityPerBatch),
        unitCode: i.unitCode || 'PCS',
        scrapPercent: Number(i.scrapPercent) || 0,
        estimatedUnitCost: Number(i.estimatedUnitCost) || 0
      }))
    };

    this.manufacturingService.createBom(request).subscribe({
      next: (res) => {
        this.isSaving = false;
        if (res.success) {
          this.toast.showSuccess('BOM created successfully in Draft status.');
          this.closeCreateModal();
          this.loadBoms();
        }
      },
      error: (err) => {
        this.isSaving = false;
        this.toast.showError(err.error?.message || 'Failed to create BOM.');
      }
    });
  }
}
