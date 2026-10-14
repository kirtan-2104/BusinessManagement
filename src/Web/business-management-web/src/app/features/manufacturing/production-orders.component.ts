import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ManufacturingService } from '../../core/services/manufacturing.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ToastService } from '../../core/services/toast.service';
import {
  ProductionOrder,
  ProductionOrderStatus,
  Bom,
  BomStatus,
  CreateProductionOrderRequest,
  IssueMaterialsRequest,
  CompleteProductionRequest,
  ProductionCostSheet
} from '../../core/models/manufacturing.models';
import { Warehouse } from '../../core/models/master-data.models';

@Component({
  selector: 'app-production-orders',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="manufacturing-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🏭</span>
            <div>
              <h1 class="page-title">Production Orders & Work in Progress</h1>
              <p class="page-subtitle">Shop-floor batch execution, WIP raw material issues, finished goods receipts & variance accounting</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadOrders()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-primary" (click)="openCreateModal()">
            <span class="icon">➕</span> Create Production Order
          </button>
        </div>
      </header>

      <!-- METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Work Orders</span>
          <span class="stat-value">{{ orders().length }}</span>
          <span class="stat-desc">All production runs</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Released / Staged</span>
          <span class="stat-value">{{ getCountByStatus(ProductionOrderStatus.Released) }}</span>
          <span class="stat-desc">Awaiting material issues</span>
        </div>
        <div class="stat-card stat-warning">
          <span class="stat-label">In Progress (WIP)</span>
          <span class="stat-value">{{ getCountByStatus(ProductionOrderStatus.InProgress) }}</span>
          <span class="stat-desc">Currently on the floor</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Completed</span>
          <span class="stat-value">{{ getCountByStatus(ProductionOrderStatus.Completed) }}</span>
          <span class="stat-desc">Finished goods in stock</span>
        </div>
      </div>

      <!-- FILTER BAR -->
      <div class="filter-bar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="input-search"
            placeholder="Search orders by order #, product, BOM code..."
            [(ngModel)]="searchQuery" />
        </div>

        <div class="filter-status">
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === null"
            (click)="selectedStatusFilter = null">
            All ({{ orders().length }})
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProductionOrderStatus.Draft"
            (click)="selectedStatusFilter = ProductionOrderStatus.Draft">
            Draft
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProductionOrderStatus.Released"
            (click)="selectedStatusFilter = ProductionOrderStatus.Released">
            Released
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProductionOrderStatus.InProgress"
            (click)="selectedStatusFilter = ProductionOrderStatus.InProgress">
            In Progress
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProductionOrderStatus.Completed"
            (click)="selectedStatusFilter = ProductionOrderStatus.Completed">
            Completed
          </button>
        </div>
      </div>

      <!-- ORDERS TABLE -->
      <div class="card-table-wrapper" *ngIf="filteredOrders().length > 0; else noOrders">
        <table class="data-table">
          <thead>
            <tr>
              <th>Order Number</th>
              <th>Finished Good Product</th>
              <th>BOM Formulation</th>
              <th>Planned Qty</th>
              <th>Completed Qty</th>
              <th>Schedule Window</th>
              <th>Status</th>
              <th class="text-right">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let order of filteredOrders()">
              <td class="bold order-code">{{ order.orderNumber }}</td>
              <td>
                <div class="prod-cell">
                  <span class="bold">{{ order.finishedGoodProductName }}</span>
                  <span class="sub-text">{{ order.finishedGoodProductCode }}</span>
                </div>
              </td>
              <td>
                <span class="bom-tag">{{ order.bomCode }}</span>
              </td>
              <td class="bold">{{ order.plannedQuantity }} {{ order.unitCode || 'PCS' }}</td>
              <td>
                <span [class.completed-val]="order.completedQuantity > 0">
                  {{ order.completedQuantity }} {{ order.unitCode || 'PCS' }}
                </span>
                <span class="scrap-val" *ngIf="order.scrappedQuantity > 0">
                  (-{{ order.scrappedQuantity }} scrap)
                </span>
              </td>
              <td>
                <div class="date-cell">
                  <span>{{ order.scheduledStartDate | date:'MMM d, y' }}</span>
                  <span class="date-arrow">→</span>
                  <span>{{ order.scheduledEndDate | date:'MMM d, y' }}</span>
                </div>
              </td>
              <td>
                <span [class]="'status-badge ' + getStatusClass(order.status)">
                  {{ getStatusLabel(order.status) }}
                </span>
              </td>
              <td class="text-right">
                <div class="row-actions">
                  <!-- Draft Action -->
                  <button
                    *ngIf="order.status === ProductionOrderStatus.Draft"
                    class="btn btn-xs btn-primary"
                    (click)="releaseOrder(order.id)">
                    🚀 Release
                  </button>

                  <!-- Released Action -->
                  <button
                    *ngIf="order.status === ProductionOrderStatus.Released"
                    class="btn btn-xs btn-warning"
                    (click)="openIssueModal(order)">
                    📤 Issue Materials
                  </button>

                  <!-- In Progress Action -->
                  <button
                    *ngIf="order.status === ProductionOrderStatus.InProgress"
                    class="btn btn-xs btn-success"
                    (click)="openCompleteModal(order)">
                    📥 Complete & Receive
                  </button>

                  <!-- Cost Sheet Action -->
                  <button
                    class="btn btn-xs btn-outline"
                    (click)="openCostSheet(order.id)">
                    📊 Cost Sheet
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <ng-template #noOrders>
        <div class="empty-state">
          <span class="empty-icon">🏭</span>
          <h3>No Production Orders Found</h3>
          <p>Schedule a manufacturing batch run from an active Bill of Materials recipe.</p>
          <button class="btn btn-primary" (click)="openCreateModal()">
            ➕ Create Production Order
          </button>
        </div>
      </ng-template>

      <!-- CREATE ORDER MODAL -->
      <div class="modal-backdrop" *ngIf="showCreateModal">
        <div class="modal-card">
          <div class="modal-header">
            <h3>🏭 New Production Order</h3>
            <button class="btn-close" (click)="closeCreateModal()">✕</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group col-span-2">
                <label>Select Active BOM Formulation *</label>
                <select class="form-control" [(ngModel)]="newOrder.bomId" (change)="onBomSelected()">
                  <option value="">-- Choose BOM --</option>
                  <option *ngFor="let b of activeBoms()" [value]="b.id">
                    {{ b.bomCode }} - {{ b.name }} (Yield: {{ b.outputQuantity }} {{ b.unitCode }} {{ b.finishedGoodProductName }})
                  </option>
                </select>
              </div>

              <div class="form-group">
                <label>Planned Output Quantity *</label>
                <input
                  type="number"
                  min="0.01"
                  step="1"
                  class="form-control"
                  [(ngModel)]="newOrder.plannedQuantity" />
              </div>

              <div class="form-group">
                <label>Unit</label>
                <input
                  type="text"
                  class="form-control"
                  [disabled]="true"
                  [value]="selectedBom()?.unitCode || 'PCS'" />
              </div>

              <div class="form-group">
                <label>Raw Material Warehouse (Source) *</label>
                <select class="form-control" [(ngModel)]="newOrder.sourceRawWarehouseId">
                  <option value="">-- Source Warehouse --</option>
                  <option *ngFor="let w of warehouses()" [value]="w.id">
                    {{ w.name }} ({{ w.code }})
                  </option>
                </select>
              </div>

              <div class="form-group">
                <label>Finished Goods Warehouse (Target) *</label>
                <select class="form-control" [(ngModel)]="newOrder.targetFinishedWarehouseId">
                  <option value="">-- Target Warehouse --</option>
                  <option *ngFor="let w of warehouses()" [value]="w.id">
                    {{ w.name }} ({{ w.code }})
                  </option>
                </select>
              </div>

              <div class="form-group">
                <label>Scheduled Start Date *</label>
                <input
                  type="date"
                  class="form-control"
                  [(ngModel)]="newOrder.scheduledStartDate" />
              </div>

              <div class="form-group">
                <label>Scheduled End Date *</label>
                <input
                  type="date"
                  class="form-control"
                  [(ngModel)]="newOrder.scheduledEndDate" />
              </div>

              <div class="form-group col-span-2">
                <label>Work Order Notes / Instructions</label>
                <textarea
                  class="form-control"
                  rows="2"
                  placeholder="Shift notes or batch tracking tags..."
                  [(ngModel)]="newOrder.notes"></textarea>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateModal()">Cancel</button>
            <button
              class="btn btn-primary"
              (click)="saveOrder()"
              [disabled]="isSaving || !isOrderFormValid()">
              <span *ngIf="isSaving">Creating...</span>
              <span *ngIf="!isSaving">Create Order (Draft)</span>
            </button>
          </div>
        </div>
      </div>

      <!-- ISSUE MATERIALS MODAL -->
      <div class="modal-backdrop" *ngIf="showIssueModal && activeOrderForIssue">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <div>
              <h3>📤 Issue Raw Materials to Floor</h3>
              <p class="modal-sub">Order {{ activeOrderForIssue.orderNumber }} - {{ activeOrderForIssue.finishedGoodProductName }}</p>
            </div>
            <button class="btn-close" (click)="closeIssueModal()">✕</button>
          </div>

          <div class="modal-body">
            <p class="issue-instruction">
              Materials will be deducted from <strong>{{ activeOrderForIssue.sourceRawWarehouseName || 'Source Warehouse' }}</strong>
              and charged to Work In Progress (WIP).
            </p>

            <div class="form-group mt-3">
              <label>Issuance Notes</label>
              <input
                type="text"
                class="form-control"
                placeholder="Batch issuance remarks..."
                [(ngModel)]="issueNotes" />
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeIssueModal()">Cancel</button>
            <button
              class="btn btn-warning"
              (click)="confirmIssueMaterials()"
              [disabled]="isProcessingAction">
              <span *ngIf="isProcessingAction">Issuing...</span>
              <span *ngIf="!isProcessingAction">Confirm Material Issue & Start Run</span>
            </button>
          </div>
        </div>
      </div>

      <!-- COMPLETE PRODUCTION MODAL -->
      <div class="modal-backdrop" *ngIf="showCompleteModal && activeOrderForComplete">
        <div class="modal-card">
          <div class="modal-header">
            <div>
              <h3>📥 Complete Production & Receive Finished Goods</h3>
              <p class="modal-sub">Order {{ activeOrderForComplete.orderNumber }} - {{ activeOrderForComplete.finishedGoodProductName }}</p>
            </div>
            <button class="btn-close" (click)="closeCompleteModal()">✕</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Completed Output Quantity *</label>
                <input
                  type="number"
                  min="0.01"
                  step="1"
                  class="form-control"
                  [(ngModel)]="completeQty" />
              </div>

              <div class="form-group">
                <label>Scrapped / Defect Quantity</label>
                <input
                  type="number"
                  min="0"
                  step="1"
                  class="form-control"
                  [(ngModel)]="scrappedQty" />
              </div>

              <div class="form-group col-span-2">
                <label>Receipt Notes / Inspection Certificate</label>
                <input
                  type="text"
                  class="form-control"
                  placeholder="QA pass, lot certification notes..."
                  [(ngModel)]="completeNotes" />
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCompleteModal()">Cancel</button>
            <button
              class="btn btn-success"
              (click)="confirmCompleteProduction()"
              [disabled]="isProcessingAction || completeQty <= 0">
              <span *ngIf="isProcessingAction">Receiving...</span>
              <span *ngIf="!isProcessingAction">Complete & Receive to Warehouse</span>
            </button>
          </div>
        </div>
      </div>

      <!-- COST SHEET MODAL -->
      <div class="modal-backdrop" *ngIf="showCostSheetModal && activeCostSheet">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <div>
              <h3>📊 Job Cost Sheet & Variance Breakdown</h3>
              <p class="modal-sub">Order {{ activeCostSheet.orderNumber }} - {{ activeCostSheet.finishedGoodProductName }}</p>
            </div>
            <button class="btn-close" (click)="closeCostSheetModal()">✕</button>
          </div>

          <div class="modal-body">
            <!-- COST SHEET KPI GRID -->
            <div class="cost-sheet-cards">
              <div class="cs-card">
                <span class="cs-label">Material Cost</span>
                <span class="cs-value">\${{ activeCostSheet.totalRawMaterialCost | number:'1.2-2' }}</span>
                <span class="cs-sub">Deducted from raw inventory</span>
              </div>
              <div class="cs-card">
                <span class="cs-label">Labor Cost</span>
                <span class="cs-value">\${{ activeCostSheet.totalLaborCost | number:'1.2-2' }}</span>
                <span class="cs-sub">Prorated for batch size</span>
              </div>
              <div class="cs-card">
                <span class="cs-label">Overhead Cost</span>
                <span class="cs-value">\${{ activeCostSheet.totalOverheadCost | number:'1.2-2' }}</span>
                <span class="cs-sub">Factory absorption</span>
              </div>
              <div class="cs-card highlight">
                <span class="cs-label">Total Job Cost</span>
                <span class="cs-value">\${{ activeCostSheet.totalProductionCost | number:'1.2-2' }}</span>
                <span class="cs-sub">WIP capitalization</span>
              </div>
            </div>

            <!-- UNIT VARIANCE COMPARISON -->
            <div class="variance-comparison">
              <div class="v-box">
                <span class="v-label">Standard BOM Unit Cost</span>
                <span class="v-val">\${{ activeCostSheet.standardUnitCost | number:'1.2-2' }}</span>
              </div>
              <div class="v-arrow">vs</div>
              <div class="v-box">
                <span class="v-label">Actual Realized Unit Cost</span>
                <span class="v-val bold">\${{ activeCostSheet.actualUnitCost | number:'1.2-2' }}</span>
              </div>
              <div class="v-arrow">➔</div>
              <div class="v-box" [class.favorable]="activeCostSheet.costVariance <= 0" [class.unfavorable]="activeCostSheet.costVariance > 0">
                <span class="v-label">Unit Variance</span>
                <span class="v-val bold">
                  {{ activeCostSheet.costVariance >= 0 ? '+' : '' }}\${{ activeCostSheet.costVariance | number:'1.2-2' }}
                  <span class="variance-tag">{{ activeCostSheet.costVariance <= 0 ? 'Favorable' : 'Unfavorable' }}</span>
                </span>
              </div>
            </div>

            <div class="production-summary-row mt-3">
              <span><strong>Planned Qty:</strong> {{ activeCostSheet.plannedQuantity }}</span>
              <span><strong>Completed Qty:</strong> {{ activeCostSheet.completedQuantity }}</span>
              <span><strong>Completion Rate:</strong>
                {{ activeCostSheet.plannedQuantity > 0 ? ((activeCostSheet.completedQuantity / activeCostSheet.plannedQuantity) * 100 | number:'1.1-1') : '0' }}%
              </span>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCostSheetModal()">Close</button>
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
      background: rgba(16, 185, 129, 0.1);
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
      color: #64748b;
    }

    .stat-value {
      font-size: 26px;
      font-weight: 700;
      color: #0f172a;
      margin: 6px 0;
    }

    .stat-desc {
      font-size: 12px;
      color: #94a3b8;
    }

    .stat-info .stat-value { color: #3b82f6; }
    .stat-warning .stat-value { color: #f59e0b; }
    .stat-success .stat-value { color: #10b981; }

    /* Filter Bar */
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
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 14px;
      outline: none;
    }

    .filter-status {
      display: flex;
      gap: 8px;
    }

    .filter-pill {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 20px;
      padding: 6px 14px;
      font-size: 13px;
      cursor: pointer;
      color: #64748b;
      font-weight: 500;
      transition: all 0.2s ease;
    }

    .filter-pill.active {
      background: #10b981;
      color: #ffffff;
      border-color: #10b981;
    }

    /* Table */
    .card-table-wrapper {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 12px;
      overflow-x: auto;
      box-shadow: 0 1px 3px rgba(0,0,0,0.05);
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 13px;
    }

    .data-table th {
      text-align: left;
      padding: 12px 16px;
      background: #f8fafc;
      color: #475569;
      font-weight: 600;
      border-bottom: 1px solid #e2e8f0;
    }

    .data-table td {
      padding: 14px 16px;
      border-bottom: 1px solid #f1f5f9;
      color: #334155;
      vertical-align: middle;
    }

    .order-code {
      font-family: monospace;
      font-size: 13px;
      color: #4f46e5;
    }

    .prod-cell {
      display: flex;
      flex-direction: column;
    }

    .sub-text {
      font-size: 12px;
      color: #64748b;
    }

    .bom-tag {
      background: #eef2ff;
      color: #4338ca;
      padding: 2px 8px;
      border-radius: 4px;
      font-weight: 600;
      font-size: 12px;
    }

    .completed-val {
      color: #059669;
      font-weight: 600;
    }

    .scrap-val {
      color: #dc2626;
      font-size: 11px;
      display: block;
    }

    .date-cell {
      display: flex;
      align-items: center;
      gap: 6px;
      font-size: 12px;
      color: #475569;
    }

    .date-arrow { color: #94a3b8; }

    .status-badge {
      display: inline-block;
      padding: 4px 10px;
      border-radius: 12px;
      font-size: 12px;
      font-weight: 600;
    }

    .badge-draft { background: #fef3c7; color: #b45309; }
    .badge-released { background: #e0f2fe; color: #0369a1; }
    .badge-inprogress { background: #fef08a; color: #854d0e; }
    .badge-completed { background: #dcfce7; color: #15803d; }
    .badge-cancelled { background: #fee2e2; color: #b91c1c; }

    .row-actions {
      display: flex;
      gap: 6px;
      justify-content: flex-end;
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
    .btn-xs { padding: 4px 8px; font-size: 12px; border-radius: 6px; }
    .btn-primary { background: #4f46e5; color: #ffffff; }
    .btn-primary:hover:not(:disabled) { background: #4338ca; }
    .btn-secondary { background: #f1f5f9; color: #334155; }
    .btn-secondary:hover:not(:disabled) { background: #e2e8f0; }
    .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #475569; }
    .btn-outline:hover:not(:disabled) { background: #f8fafc; }
    .btn-success { background: #10b981; color: #ffffff; }
    .btn-success:hover:not(:disabled) { background: #059669; }
    .btn-warning { background: #f59e0b; color: #ffffff; }
    .btn-warning:hover:not(:disabled) { background: #d97706; }

    /* Modals */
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
      max-width: 600px;
      max-height: 90vh;
      display: flex;
      flex-direction: column;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
    }

    .modal-lg { max-width: 800px; }

    .modal-header {
      padding: 16px 24px;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
    }

    .modal-sub {
      font-size: 13px;
      color: #64748b;
      margin: 4px 0 0 0;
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

    /* Cost Sheet Grid */
    .cost-sheet-cards {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 12px;
      margin-bottom: 20px;
    }

    .cs-card {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 12px;
      display: flex;
      flex-direction: column;
    }

    .cs-label { font-size: 11px; text-transform: uppercase; font-weight: 600; color: #64748b; }
    .cs-value { font-size: 18px; font-weight: 700; color: #0f172a; margin: 4px 0; }
    .cs-sub { font-size: 11px; color: #94a3b8; }
    .cs-card.highlight { background: #eef2ff; border-color: #c7d2fe; }
    .cs-card.highlight .cs-value { color: #4338ca; }

    .variance-comparison {
      display: flex;
      align-items: center;
      justify-content: space-around;
      background: #f1f5f9;
      border-radius: 8px;
      padding: 16px;
    }

    .v-box {
      display: flex;
      flex-direction: column;
      align-items: center;
    }

    .v-label { font-size: 12px; color: #64748b; font-weight: 500; }
    .v-val { font-size: 18px; color: #1e293b; margin-top: 4px; }
    .v-arrow { font-size: 18px; color: #94a3b8; }

    .v-box.favorable .v-val { color: #15803d; }
    .v-box.unfavorable .v-val { color: #b91c1c; }

    .variance-tag {
      font-size: 11px;
      padding: 2px 6px;
      border-radius: 4px;
      margin-left: 6px;
      font-weight: 600;
    }

    .favorable .variance-tag { background: #dcfce7; color: #15803d; }
    .unfavorable .variance-tag { background: #fee2e2; color: #b91c1c; }

    .production-summary-row {
      display: flex;
      justify-content: space-between;
      background: #f8fafc;
      padding: 12px 16px;
      border-radius: 8px;
      font-size: 13px;
      color: #475569;
    }

    .issue-instruction {
      font-size: 14px;
      color: #334155;
      line-height: 1.5;
    }

    .empty-state {
      text-align: center;
      padding: 60px 20px;
      background: #ffffff;
      border: 1px dashed #cbd5e1;
      border-radius: 12px;
    }

    .empty-icon { font-size: 48px; display: block; margin-bottom: 12px; }
    .bold { font-weight: 600; }
    .text-right { text-align: right; }
    .mt-3 { margin-top: 16px; }
  `]
})
export class ProductionOrdersComponent implements OnInit {
  private readonly manufacturingService = inject(ManufacturingService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly toast = inject(ToastService);

  readonly ProductionOrderStatus = ProductionOrderStatus;

  orders = signal<ProductionOrder[]>([]);
  boms = signal<Bom[]>([]);
  warehouses = signal<Warehouse[]>([]);

  searchQuery = '';
  selectedStatusFilter: ProductionOrderStatus | null = null;

  // Create Modal
  showCreateModal = false;
  isSaving = false;
  newOrder: {
    bomId: string;
    plannedQuantity: number;
    sourceRawWarehouseId: string;
    targetFinishedWarehouseId: string;
    scheduledStartDate: string;
    scheduledEndDate: string;
    notes: string;
  } = {
    bomId: '',
    plannedQuantity: 10,
    sourceRawWarehouseId: '',
    targetFinishedWarehouseId: '',
    scheduledStartDate: new Date().toISOString().substring(0, 10),
    scheduledEndDate: new Date(Date.now() + 7 * 86400000).toISOString().substring(0, 10),
    notes: ''
  };

  // Issue Materials Modal
  showIssueModal = false;
  activeOrderForIssue: ProductionOrder | null = null;
  issueNotes = '';
  isProcessingAction = false;

  // Complete Production Modal
  showCompleteModal = false;
  activeOrderForComplete: ProductionOrder | null = null;
  completeQty = 0;
  scrappedQty = 0;
  completeNotes = '';

  // Cost Sheet Modal
  showCostSheetModal = false;
  activeCostSheet: ProductionCostSheet | null = null;

  ngOnInit(): void {
    this.loadOrders();
    this.loadBoms();
    this.loadWarehouses();
  }

  loadOrders(): void {
    this.manufacturingService.getOrders().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.orders.set(res.data);
        }
      },
      error: () => this.toast.showError('Failed to load production orders.')
    });
  }

  loadBoms(): void {
    this.manufacturingService.getBoms().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.boms.set(res.data);
        }
      }
    });
  }

  loadWarehouses(): void {
    this.masterDataService.getWarehouses(undefined, true).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.warehouses.set(res.data);
        }
      }
    });
  }

  activeBoms(): Bom[] {
    return this.boms().filter(b => b.status === BomStatus.Active);
  }

  selectedBom(): Bom | undefined {
    return this.boms().find(b => b.id === this.newOrder.bomId);
  }

  onBomSelected(): void {
    const bom = this.selectedBom();
    if (bom && (!this.newOrder.plannedQuantity || this.newOrder.plannedQuantity <= 0)) {
      this.newOrder.plannedQuantity = bom.outputQuantity;
    }
  }

  filteredOrders(): ProductionOrder[] {
    return this.orders().filter(o => {
      const matchesSearch = !this.searchQuery ||
        o.orderNumber.toLowerCase().includes(this.searchQuery.toLowerCase()) ||
        o.finishedGoodProductName.toLowerCase().includes(this.searchQuery.toLowerCase()) ||
        o.bomCode.toLowerCase().includes(this.searchQuery.toLowerCase());

      const matchesStatus = this.selectedStatusFilter === null || o.status === this.selectedStatusFilter;
      return matchesSearch && matchesStatus;
    });
  }

  getCountByStatus(status: ProductionOrderStatus): number {
    return this.orders().filter(o => o.status === status).length;
  }

  getStatusClass(status: ProductionOrderStatus): string {
    switch (status) {
      case ProductionOrderStatus.Draft: return 'badge-draft';
      case ProductionOrderStatus.Released: return 'badge-released';
      case ProductionOrderStatus.InProgress: return 'badge-inprogress';
      case ProductionOrderStatus.Completed: return 'badge-completed';
      case ProductionOrderStatus.Cancelled: return 'badge-cancelled';
      default: return '';
    }
  }

  getStatusLabel(status: ProductionOrderStatus): string {
    switch (status) {
      case ProductionOrderStatus.Draft: return 'Draft';
      case ProductionOrderStatus.Released: return 'Released';
      case ProductionOrderStatus.InProgress: return 'In Progress';
      case ProductionOrderStatus.Completed: return 'Completed';
      case ProductionOrderStatus.Cancelled: return 'Cancelled';
      default: return 'Unknown';
    }
  }

  releaseOrder(id: string): void {
    this.manufacturingService.releaseOrder(id).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Order released to shop floor!');
          this.loadOrders();
        }
      },
      error: (err) => this.toast.showError(err.error?.message || 'Failed to release order.')
    });
  }

  // --- Create Order Modal ---
  openCreateModal(): void {
    this.newOrder = {
      bomId: '',
      plannedQuantity: 10,
      sourceRawWarehouseId: this.warehouses().length > 0 ? this.warehouses()[0].id : '',
      targetFinishedWarehouseId: this.warehouses().length > 0 ? this.warehouses()[0].id : '',
      scheduledStartDate: new Date().toISOString().substring(0, 10),
      scheduledEndDate: new Date(Date.now() + 7 * 86400000).toISOString().substring(0, 10),
      notes: ''
    };
    this.showCreateModal = true;
  }

  closeCreateModal(): void {
    this.showCreateModal = false;
  }

  isOrderFormValid(): boolean {
    return (
      !!this.newOrder.bomId &&
      this.newOrder.plannedQuantity > 0 &&
      !!this.newOrder.sourceRawWarehouseId &&
      !!this.newOrder.targetFinishedWarehouseId &&
      !!this.newOrder.scheduledStartDate &&
      !!this.newOrder.scheduledEndDate
    );
  }

  saveOrder(): void {
    if (!this.isOrderFormValid()) return;

    this.isSaving = true;
    const request: CreateProductionOrderRequest = {
      bomId: this.newOrder.bomId,
      plannedQuantity: Number(this.newOrder.plannedQuantity),
      sourceRawWarehouseId: this.newOrder.sourceRawWarehouseId,
      targetFinishedWarehouseId: this.newOrder.targetFinishedWarehouseId,
      scheduledStartDate: new Date(this.newOrder.scheduledStartDate).toISOString(),
      scheduledEndDate: new Date(this.newOrder.scheduledEndDate).toISOString(),
      notes: this.newOrder.notes ? this.newOrder.notes.trim() : undefined
    };

    this.manufacturingService.createOrder(request).subscribe({
      next: (res) => {
        this.isSaving = false;
        if (res.success) {
          this.toast.showSuccess(`Production order ${res.data?.orderNumber} created!`);
          this.closeCreateModal();
          this.loadOrders();
        }
      },
      error: (err) => {
        this.isSaving = false;
        this.toast.showError(err.error?.message || 'Failed to create production order.');
      }
    });
  }

  // --- Issue Materials ---
  openIssueModal(order: ProductionOrder): void {
    this.activeOrderForIssue = order;
    this.issueNotes = '';
    this.showIssueModal = true;
  }

  closeIssueModal(): void {
    this.showIssueModal = false;
    this.activeOrderForIssue = null;
  }

  confirmIssueMaterials(): void {
    if (!this.activeOrderForIssue) return;

    this.isProcessingAction = true;
    const request: IssueMaterialsRequest = {
      items: [], // Auto-calculate from BOM recipe
      notes: this.issueNotes || undefined
    };

    this.manufacturingService.issueMaterials(this.activeOrderForIssue.id, request).subscribe({
      next: (res) => {
        this.isProcessingAction = false;
        if (res.success) {
          this.toast.showSuccess('Materials successfully issued. Order is now In Progress!');
          this.closeIssueModal();
          this.loadOrders();
        }
      },
      error: (err) => {
        this.isProcessingAction = false;
        this.toast.showError(err.error?.message || 'Failed to issue materials.');
      }
    });
  }

  // --- Complete Production ---
  openCompleteModal(order: ProductionOrder): void {
    this.activeOrderForComplete = order;
    this.completeQty = order.plannedQuantity;
    this.scrappedQty = 0;
    this.completeNotes = '';
    this.showCompleteModal = true;
  }

  closeCompleteModal(): void {
    this.showCompleteModal = false;
    this.activeOrderForComplete = null;
  }

  confirmCompleteProduction(): void {
    if (!this.activeOrderForComplete) return;

    this.isProcessingAction = true;
    const request: CompleteProductionRequest = {
      completedQuantity: Number(this.completeQty),
      scrappedQuantity: Number(this.scrappedQty),
      notes: this.completeNotes || undefined
    };

    this.manufacturingService.completeOrder(this.activeOrderForComplete.id, request).subscribe({
      next: (res) => {
        this.isProcessingAction = false;
        if (res.success) {
          this.toast.showSuccess(`Batch completed! Received ${res.data?.completedQuantity} finished goods into stock.`);
          this.closeCompleteModal();
          this.loadOrders();
        }
      },
      error: (err) => {
        this.isProcessingAction = false;
        this.toast.showError(err.error?.message || 'Failed to complete production.');
      }
    });
  }

  // --- Cost Sheet ---
  openCostSheet(orderId: string): void {
    this.manufacturingService.getCostSheet(orderId).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.activeCostSheet = res.data;
          this.showCostSheetModal = true;
        }
      },
      error: (err) => this.toast.showError(err.error?.message || 'Failed to retrieve job cost sheet.')
    });
  }

  closeCostSheetModal(): void {
    this.showCostSheetModal = false;
    this.activeCostSheet = null;
  }
}
