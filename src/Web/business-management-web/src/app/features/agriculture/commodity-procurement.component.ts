import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AgricultureService } from '../../core/services/agriculture.service';
import { ToastService } from '../../core/services/toast.service';
import {
  CropSeasonDto,
  CommodityDto,
  MandiMarketPriceDto,
  WeighbridgeTicketDto,
  HarvestLotDto,
  StorageBinDto,
  SeasonType,
  CommodityCategory,
  QualityGrade,
  LotStatus,
  CreateCropSeasonRequest,
  CreateCommodityRequest,
  RecordMandiPriceRequest,
  CreateWeighbridgeTicketRequest,
  CreateHarvestLotRequest,
  InspectHarvestLotRequest,
  AllocateHarvestLotStorageRequest
} from '../../core/models/agriculture.models';

@Component({
  selector: 'app-commodity-procurement',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="agriculture-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🌾</span>
            <div>
              <h1 class="page-title">Agri-Commodity & Farmer Procurement</h1>
              <p class="page-subtitle">Track crop seasons, mandi benchmark pricing, weighbridge intake tickets, and harvest lot grading</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadAllData()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-outline" (click)="openCreateWeighbridgeModal()">
            <span class="icon">⚖️</span> Weighbridge Ticket
          </button>
          <button class="btn btn-outline" (click)="openRecordMandiPriceModal()">
            <span class="icon">📈</span> Record Mandi Price
          </button>
          <button class="btn btn-secondary" (click)="openCreateSeasonModal()">
            <span class="icon">📅</span> Add Season
          </button>
          <button class="btn btn-primary" (click)="openCreateHarvestLotModal()">
            <span class="icon">➕</span> Receive Harvest Lot
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Lots</span>
          <span class="stat-value">{{ harvestLots().length }}</span>
          <span class="stat-desc">Intake harvest lots</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Total Intake Weight</span>
          <span class="stat-value">{{ getTotalIntakeWeightMT() | number:'1.1-1' }} MT</span>
          <span class="stat-desc">{{ getTotalIntakeWeightKg() | number:'1.0-0' }} kg processed</span>
        </div>
        <div class="stat-card stat-primary">
          <span class="stat-label">Procurement Value</span>
          <span class="stat-value">{{ getTotalProcurementValue() | currency }}</span>
          <span class="stat-desc">Paid to farmers</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Quality Inspected</span>
          <span class="stat-value">{{ getInspectedLotsCount() }}</span>
          <span class="stat-desc">Graded & moisture verified</span>
        </div>
        <div class="stat-card">
          <span class="stat-label">Active Seasons</span>
          <span class="stat-value">{{ getActiveSeasonsCount() }}</span>
          <span class="stat-desc">{{ commodities().length }} commodities cataloged</span>
        </div>
      </div>

      <!-- MAIN TABS -->
      <div class="tabs-header">
        <button
          class="tab-btn"
          [class.active]="activeTab === 'lots'"
          (click)="activeTab = 'lots'">
          🌾 Harvest Lots ({{ harvestLots().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'mandi'"
          (click)="activeTab = 'mandi'">
          📊 Mandi Market Pricing ({{ mandiPrices().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'weighbridge'"
          (click)="activeTab = 'weighbridge'">
          ⚖️ Weighbridge Tickets ({{ weighbridgeTickets().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'seasons'"
          (click)="activeTab = 'seasons'">
          📅 Crop Seasons ({{ seasons().length }})
        </button>
      </div>

      <!-- TAB 1: HARVEST LOTS -->
      <section *ngIf="activeTab === 'lots'" class="tab-content">
        <!-- FILTER BAR -->
        <div class="filter-bar">
          <div class="search-box">
            <span class="search-icon">🔍</span>
            <input
              type="text"
              class="input-search"
              placeholder="Search by lot #, farmer, commodity, season..."
              [(ngModel)]="lotSearch" />
          </div>

          <div class="filter-pills">
            <button
              class="filter-pill"
              [class.active]="lotStatusFilter === null"
              (click)="lotStatusFilter = null">
              All Statuses
            </button>
            <button
              class="filter-pill"
              [class.active]="lotStatusFilter === LotStatus.Received"
              (click)="lotStatusFilter = LotStatus.Received">
              Received
            </button>
            <button
              class="filter-pill"
              [class.active]="lotStatusFilter === LotStatus.QualityInspected"
              (click)="lotStatusFilter = LotStatus.QualityInspected">
              Inspected
            </button>
            <button
              class="filter-pill"
              [class.active]="lotStatusFilter === LotStatus.InStorage"
              (click)="lotStatusFilter = LotStatus.InStorage">
              In Storage
            </button>
            <button
              class="filter-pill"
              [class.active]="lotStatusFilter === LotStatus.Processed"
              (click)="lotStatusFilter = LotStatus.Processed">
              Processed
            </button>
          </div>
        </div>

        <!-- HARVEST LOTS TABLE -->
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Lot # / Date</th>
                <th>Commodity & Season</th>
                <th>Farmer (Producer)</th>
                <th>Net Weight</th>
                <th>Moisture & Grade</th>
                <th>Price / Value</th>
                <th>Status</th>
                <th>Storage Bin</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let lot of filteredLots()">
                <td>
                  <div class="cell-main">
                    <span class="font-bold text-primary">{{ lot.lotNumber }}</span>
                    <span class="sub-text">{{ lot.harvestDate | date:'mediumDate' }}</span>
                  </div>
                </td>
                <td>
                  <div class="cell-main">
                    <span class="font-bold">{{ lot.commodityName }}</span>
                    <span class="badge-tag">{{ lot.cropSeasonName }}</span>
                  </div>
                </td>
                <td>
                  <div class="cell-main">
                    <span class="font-bold">{{ lot.farmerName }}</span>
                    <span *ngIf="lot.weighbridgeTicketNumber" class="sub-text">WB: {{ lot.weighbridgeTicketNumber }}</span>
                  </div>
                </td>
                <td>
                  <span class="font-bold">{{ (lot.netWeightKg / 1000) | number:'1.2-2' }} MT</span>
                  <span class="sub-text">{{ lot.netWeightKg | number:'1.0-0' }} kg</span>
                </td>
                <td>
                  <div class="cell-main">
                    <span class="badge-tag" [ngClass]="getGradeBadgeClass(lot.qualityGrade)">
                      {{ getQualityGradeName(lot.qualityGrade) }}
                    </span>
                    <span class="sub-text">Moisture: {{ lot.moisturePercentage | number:'1.1-1' }}%</span>
                  </div>
                </td>
                <td>
                  <span class="font-bold text-success">{{ lot.totalProcurementAmount | currency }}</span>
                  <span class="sub-text">{{ lot.agreedPricePerKg | currency }}/kg</span>
                </td>
                <td>
                  <span class="status-badge" [ngClass]="getLotStatusClass(lot.status)">
                    {{ getLotStatusName(lot.status) }}
                  </span>
                </td>
                <td>
                  <span *ngIf="lot.storageBinCode" class="badge-tag badge-info">
                    {{ lot.storageBinCode }}
                  </span>
                  <span *ngIf="!lot.storageBinCode" class="text-muted">Unallocated</span>
                </td>
                <td class="text-right">
                  <div class="action-buttons">
                    <button
                      *ngIf="lot.status === LotStatus.Received"
                      class="btn-sm btn-outline text-primary"
                      (click)="openInspectModal(lot)">
                      🔍 Inspect
                    </button>
                    <button
                      *ngIf="lot.status === LotStatus.QualityInspected"
                      class="btn-sm btn-primary"
                      (click)="openAllocateModal(lot)">
                      🏢 Allocate Silo
                    </button>
                    <button
                      *ngIf="lot.status === LotStatus.InStorage"
                      class="btn-sm btn-secondary"
                      (click)="markProcessed(lot.id)">
                      ⚙️ Process
                    </button>
                    <button
                      *ngIf="lot.status === LotStatus.Processed"
                      class="btn-sm btn-success"
                      (click)="markDispatched(lot.id)">
                      🚚 Dispatch
                    </button>
                  </div>
                </td>
              </tr>
              <tr *ngIf="filteredLots().length === 0">
                <td colspan="9" class="empty-state">No harvest lots found matching criteria.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 2: MANDI MARKET PRICES -->
      <section *ngIf="activeTab === 'mandi'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Date</th>
                <th>Mandi / APMC Market</th>
                <th>State</th>
                <th>Commodity</th>
                <th>Grade</th>
                <th>Min Price (Qtl)</th>
                <th>Max Price (Qtl)</th>
                <th>Modal Benchmark</th>
                <th>Arrivals (MT)</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let m of mandiPrices()">
                <td>{{ m.priceDate | date:'mediumDate' }}</td>
                <td class="font-bold">{{ m.mandiMarketName }}</td>
                <td>{{ m.state }}</td>
                <td class="font-bold">{{ m.commodityName }}</td>
                <td>
                  <span class="badge-tag" [ngClass]="getGradeBadgeClass(m.qualityGrade)">
                    {{ getQualityGradeName(m.qualityGrade) }}
                  </span>
                </td>
                <td>{{ m.minPricePerQuintal | currency }}</td>
                <td>{{ m.maxPricePerQuintal | currency }}</td>
                <td class="font-bold text-success">{{ m.modalPricePerQuintal | currency }}</td>
                <td>{{ m.arrivalsQuantityMT | number:'1.0-0' }} MT</td>
              </tr>
              <tr *ngIf="mandiPrices().length === 0">
                <td colspan="9" class="empty-state">No mandi market benchmark records logged yet.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 3: WEIGHBRIDGE -->
      <section *ngIf="activeTab === 'weighbridge'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Ticket #</th>
                <th>Timestamp</th>
                <th>Vehicle #</th>
                <th>Driver</th>
                <th>Gross (kg)</th>
                <th>Tare (kg)</th>
                <th>Net Weight (kg / MT)</th>
                <th>Weighmaster</th>
                <th>Remarks</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let wb of weighbridgeTickets()">
                <td class="font-bold text-primary">{{ wb.ticketNumber }}</td>
                <td>{{ wb.ticketTime | date:'short' }}</td>
                <td class="font-bold">{{ wb.vehicleNumber }}</td>
                <td>{{ wb.driverName }}</td>
                <td>{{ wb.grossWeightKg | number:'1.0-0' }} kg</td>
                <td>{{ wb.tareWeightKg | number:'1.0-0' }} kg</td>
                <td>
                  <span class="font-bold text-success">{{ wb.netWeightKg | number:'1.0-0' }} kg</span>
                  <span class="sub-text">({{ (wb.netWeightKg / 1000) | number:'1.2-2' }} MT)</span>
                </td>
                <td>{{ wb.weighmasterName }}</td>
                <td>{{ wb.remarks || '—' }}</td>
              </tr>
              <tr *ngIf="weighbridgeTickets().length === 0">
                <td colspan="9" class="empty-state">No weighbridge intake tickets generated yet.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 4: CROP SEASONS -->
      <section *ngIf="activeTab === 'seasons'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Season Name</th>
                <th>Type</th>
                <th>Year</th>
                <th>Start Date</th>
                <th>End Date</th>
                <th>Status</th>
                <th>Description</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let s of seasons()">
                <td class="font-bold">{{ s.seasonName }}</td>
                <td>{{ getSeasonTypeName(s.seasonType) }}</td>
                <td>{{ s.year }}</td>
                <td>{{ s.startDate | date:'mediumDate' }}</td>
                <td>{{ s.endDate | date:'mediumDate' }}</td>
                <td>
                  <span class="status-badge" [class.badge-success]="s.isActive" [class.badge-danger]="!s.isActive">
                    {{ s.isActive ? 'Active' : 'Closed' }}
                  </span>
                </td>
                <td>{{ s.description || '—' }}</td>
                <td class="text-right">
                  <button
                    *ngIf="s.isActive"
                    class="btn-sm btn-outline text-danger"
                    (click)="setSeasonActive(s.id, false)">
                    Close Season
                  </button>
                  <button
                    *ngIf="!s.isActive"
                    class="btn-sm btn-primary"
                    (click)="setSeasonActive(s.id, true)">
                    Re-Activate
                  </button>
                </td>
              </tr>
              <tr *ngIf="seasons().length === 0">
                <td colspan="8" class="empty-state">No crop seasons configured.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- MODAL: RECEIVE HARVEST LOT -->
      <div *ngIf="showCreateLotModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Receive Farmer Harvest Lot</h3>
            <button class="btn-close" (click)="showCreateLotModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Crop Season *</label>
                <select [(ngModel)]="newLot.cropSeasonId" class="form-input">
                  <option *ngFor="let s of seasons()" [value]="s.id">{{ s.seasonName }} ({{ s.year }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Commodity *</label>
                <select [(ngModel)]="newLot.commodityId" class="form-input">
                  <option *ngFor="let c of commodities()" [value]="c.id">{{ c.name }} ({{ c.commodityCode }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Farmer / Producer Name *</label>
                <input type="text" [(ngModel)]="newLot.farmerName" placeholder="e.g. Ramswaroop Meena" class="form-input" />
              </div>
              <div class="form-group">
                <label>Harvest Date *</label>
                <input type="date" [(ngModel)]="newLot.harvestDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Net Intake Weight (kg) *</label>
                <input type="number" [(ngModel)]="newLot.netWeightKg" class="form-input" />
              </div>
              <div class="form-group">
                <label>Agreed Price Per Kg ($) *</label>
                <input type="number" [(ngModel)]="newLot.agreedPricePerKg" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Initial Moisture (%)</label>
                <input type="number" [(ngModel)]="newLot.moisturePercentage" step="0.1" class="form-input" />
              </div>
              <div class="form-group">
                <label>Initial Quality Grade</label>
                <select [(ngModel)]="newLot.qualityGrade" class="form-input">
                  <option [ngValue]="QualityGrade.GradeA">Grade A (Premium)</option>
                  <option [ngValue]="QualityGrade.GradeB">Grade B (Standard)</option>
                  <option [ngValue]="QualityGrade.GradeC">Grade C (Commercial)</option>
                  <option [ngValue]="QualityGrade.FAQ">Fair Average Quality (FAQ)</option>
                </select>
              </div>
              <div class="form-group">
                <label>Linked Weighbridge Ticket</label>
                <select [(ngModel)]="newLot.weighbridgeTicketId" class="form-input">
                  <option [ngValue]="null">-- None --</option>
                  <option *ngFor="let wb of weighbridgeTickets()" [value]="wb.id">
                    {{ wb.ticketNumber }} ({{ wb.netWeightKg }} kg) - {{ wb.vehicleNumber }}
                  </option>
                </select>
              </div>
            </div>
            <div class="form-group full-width">
              <label>Procurement Notes / Farm Gate Location</label>
              <textarea [(ngModel)]="newLot.notes" rows="2" class="form-input" placeholder="Farm plot, pesticide declarations, payment method..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateLotModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveHarvestLot()">Save Harvest Intake</button>
          </div>
        </div>
      </div>

      <!-- MODAL: INSPECT LOT -->
      <div *ngIf="showInspectModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Quality & Moisture Inspection: {{ activeLotAction?.lotNumber }}</h3>
            <button class="btn-close" (click)="showInspectModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Verified Moisture Percentage (%) *</label>
                <input type="number" [(ngModel)]="inspectReq.moisturePercentage" step="0.1" class="form-input" />
              </div>
              <div class="form-group">
                <label>Assigned Quality Grade *</label>
                <select [(ngModel)]="inspectReq.qualityGrade" class="form-input">
                  <option [ngValue]="QualityGrade.GradeA">Grade A (Export / Seed Quality)</option>
                  <option [ngValue]="QualityGrade.GradeB">Grade B (Milling Standard)</option>
                  <option [ngValue]="QualityGrade.GradeC">Grade C (Feed / Industrial)</option>
                  <option [ngValue]="QualityGrade.FAQ">Fair Average Quality (FAQ)</option>
                  <option [ngValue]="QualityGrade.Rejected">Rejected (High Moisture/Foreign Matter)</option>
                </select>
              </div>
            </div>
            <div class="form-group full-width">
              <label>Inspector Remarks & Lab Results</label>
              <textarea [(ngModel)]="inspectReq.qualityInspectorRemarks" rows="2" class="form-input" placeholder="Foreign matter % checked, insect damage free, kernel uniformity..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showInspectModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="submitInspection()">Confirm Quality Inspection</button>
          </div>
        </div>
      </div>

      <!-- MODAL: ALLOCATE STORAGE -->
      <div *ngIf="showAllocateModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Allocate Storage Bin: {{ activeLotAction?.lotNumber }}</h3>
            <button class="btn-close" (click)="showAllocateModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-group">
              <label>Available Storage Bin / Silo *</label>
              <select [(ngModel)]="allocateReq.storageBinId" class="form-input">
                <option *ngFor="let b of storageBins()" [value]="b.id">
                  {{ b.facilityName }} - {{ b.binCode }} (Avail: {{ b.availableCapacityMT | number:'1.1-1' }} MT)
                </option>
              </select>
            </div>
            <p class="sub-text mt-2">
              Lot Net Weight: <strong>{{ ((activeLotAction?.netWeightKg || 0) / 1000) | number:'1.2-2' }} MT</strong>
            </p>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showAllocateModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="submitAllocation()">Confirm Bin Allocation</button>
          </div>
        </div>
      </div>

      <!-- MODAL: RECORD MANDI PRICE -->
      <div *ngIf="showMandiPriceModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Record Mandi Market Benchmark</h3>
            <button class="btn-close" (click)="showMandiPriceModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Mandi Market Name *</label>
                <input type="text" [(ngModel)]="newMandiPrice.mandiMarketName" placeholder="e.g. Kota APMC Mandi" class="form-input" />
              </div>
              <div class="form-group">
                <label>State / Region *</label>
                <input type="text" [(ngModel)]="newMandiPrice.state" placeholder="e.g. Rajasthan" class="form-input" />
              </div>
              <div class="form-group">
                <label>Commodity *</label>
                <select [(ngModel)]="newMandiPrice.commodityId" class="form-input">
                  <option *ngFor="let c of commodities()" [value]="c.id">{{ c.name }}</option>
                </select>
              </div>
              <div class="form-group">
                <label>Price Date *</label>
                <input type="date" [(ngModel)]="newMandiPrice.priceDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Min Price / Quintal ($) *</label>
                <input type="number" [(ngModel)]="newMandiPrice.minPricePerQuintal" class="form-input" />
              </div>
              <div class="form-group">
                <label>Max Price / Quintal ($) *</label>
                <input type="number" [(ngModel)]="newMandiPrice.maxPricePerQuintal" class="form-input" />
              </div>
              <div class="form-group">
                <label>Modal Benchmark Price ($) *</label>
                <input type="number" [(ngModel)]="newMandiPrice.modalPricePerQuintal" class="form-input" />
              </div>
              <div class="form-group">
                <label>Arrivals Quantity (MT)</label>
                <input type="number" [(ngModel)]="newMandiPrice.arrivalsQuantityMT" class="form-input" />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showMandiPriceModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveMandiPrice()">Save Benchmark</button>
          </div>
        </div>
      </div>

      <!-- MODAL: WEIGHBRIDGE -->
      <div *ngIf="showWeighbridgeModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Create Weighbridge Ticket</h3>
            <button class="btn-close" (click)="showWeighbridgeModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Vehicle Number *</label>
                <input type="text" [(ngModel)]="newWeighbridge.vehicleNumber" placeholder="e.g. RJ-20-GB-1122" class="form-input" />
              </div>
              <div class="form-group">
                <label>Driver Name *</label>
                <input type="text" [(ngModel)]="newWeighbridge.driverName" placeholder="e.g. Kishan Lal" class="form-input" />
              </div>
              <div class="form-group">
                <label>Gross Weight (kg) *</label>
                <input type="number" [(ngModel)]="newWeighbridge.grossWeightKg" class="form-input" />
              </div>
              <div class="form-group">
                <label>Tare Weight (kg) *</label>
                <input type="number" [(ngModel)]="newWeighbridge.tareWeightKg" class="form-input" />
              </div>
              <div class="form-group">
                <label>Weighmaster Name *</label>
                <input type="text" [(ngModel)]="newWeighbridge.weighmasterName" placeholder="e.g. Om Prakash" class="form-input" />
              </div>
              <div class="form-group">
                <label>Ticket Timestamp *</label>
                <input type="datetime-local" [(ngModel)]="newWeighbridge.ticketTime" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Remarks</label>
              <textarea [(ngModel)]="newWeighbridge.remarks" rows="2" class="form-input" placeholder="Weighbridge calibration cert valid..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showWeighbridgeModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveWeighbridgeTicket()">Generate Ticket</button>
          </div>
        </div>
      </div>

      <!-- MODAL: NEW SEASON -->
      <div *ngIf="showSeasonModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Add Crop Season</h3>
            <button class="btn-close" (click)="showSeasonModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Season Name *</label>
                <input type="text" [(ngModel)]="newSeason.seasonName" placeholder="e.g. Kharif 2026" class="form-input" />
              </div>
              <div class="form-group">
                <label>Season Type *</label>
                <select [(ngModel)]="newSeason.seasonType" class="form-input">
                  <option [ngValue]="SeasonType.Kharif">Kharif (Monsoon)</option>
                  <option [ngValue]="SeasonType.Rabi">Rabi (Winter)</option>
                  <option [ngValue]="SeasonType.Zaid">Zaid (Summer)</option>
                  <option [ngValue]="SeasonType.Spring">Spring</option>
                  <option [ngValue]="SeasonType.Summer">Summer</option>
                  <option [ngValue]="SeasonType.Autumn">Autumn</option>
                </select>
              </div>
              <div class="form-group">
                <label>Harvest Year *</label>
                <input type="number" [(ngModel)]="newSeason.year" class="form-input" />
              </div>
              <div class="form-group">
                <label>Start Date *</label>
                <input type="date" [(ngModel)]="newSeason.startDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>End Date *</label>
                <input type="date" [(ngModel)]="newSeason.endDate" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Description</label>
              <textarea [(ngModel)]="newSeason.description" rows="2" class="form-input" placeholder="Major target crops and climatic conditions..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showSeasonModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveSeason()">Create Season</button>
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
      background: rgba(34, 197, 94, 0.1);
      padding: 0.6rem;
      border-radius: 12px;
      border: 1px solid rgba(34, 197, 94, 0.2);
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
    .tab-btn.active { color: #16a34a; border-bottom-color: #16a34a; }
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
    .filter-pills {
      display: flex;
      gap: 0.4rem;
    }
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
    .text-primary { color: #16a34a; }
    .sub-text { font-size: 0.75rem; color: #64748b; }
    .status-badge {
      display: inline-block;
      padding: 0.25rem 0.6rem;
      border-radius: 9999px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-received { background: #f1f5f9; color: #475569; }
    .badge-inspected { background: #e0f2fe; color: #0369a1; }
    .badge-instorage, .badge-success { background: #dcfce7; color: #15803d; }
    .badge-processed { background: #fef3c7; color: #b45309; }
    .badge-dispatched { background: #e0e7ff; color: #4338ca; }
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
    .badge-grade-a { background: #dcfce7; color: #15803d; font-weight: 700; }
    .badge-grade-b { background: #e0f2fe; color: #0369a1; }
    .badge-grade-c { background: #fef3c7; color: #b45309; }
    .badge-grade-faq { background: #f1f5f9; color: #475569; }
    .badge-grade-rejected { background: #fee2e2; color: #b91c1c; }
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
    .btn-primary { background: #16a34a; color: #ffffff; }
    .btn-primary:hover { background: #15803d; }
    .btn-secondary { background: #f1f5f9; color: #0f172a; border: 1px solid #cbd5e1; }
    .btn-secondary:hover { background: #e2e8f0; }
    .btn-outline { background: #ffffff; border: 1px solid #cbd5e1; color: #334155; }
    .btn-outline:hover { background: #f8fafc; }
    .btn-sm { padding: 0.3rem 0.6rem; font-size: 0.75rem; }
    .text-right { text-align: right; }
    .text-success { color: #16a34a; }
    .text-danger { color: #dc2626; }
    .text-muted { color: #94a3b8; }
    .mt-2 { margin-top: 0.5rem; }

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
export class CommodityProcurementComponent implements OnInit {
  private readonly agriService = inject(AgricultureService);
  private readonly toastService = inject(ToastService);

  readonly SeasonType = SeasonType;
  readonly CommodityCategory = CommodityCategory;
  readonly QualityGrade = QualityGrade;
  readonly LotStatus = LotStatus;

  activeTab: 'lots' | 'mandi' | 'weighbridge' | 'seasons' = 'lots';

  // Signals
  harvestLots = signal<HarvestLotDto[]>([]);
  mandiPrices = signal<MandiMarketPriceDto[]>([]);
  weighbridgeTickets = signal<WeighbridgeTicketDto[]>([]);
  seasons = signal<CropSeasonDto[]>([]);
  commodities = signal<CommodityDto[]>([]);
  storageBins = signal<StorageBinDto[]>([]);

  // Search & Filter
  lotSearch = '';
  lotStatusFilter: LotStatus | null = null;
  activeLotAction: HarvestLotDto | null = null;

  // Modals
  showCreateLotModal = false;
  showInspectModal = false;
  showAllocateModal = false;
  showMandiPriceModal = false;
  showWeighbridgeModal = false;
  showSeasonModal = false;

  // Forms
  newLot: CreateHarvestLotRequest = {
    cropSeasonId: '',
    commodityId: '',
    farmerPartyId: '00000000-0000-0000-0000-000000000001',
    farmerName: '',
    harvestDate: new Date().toISOString().substring(0, 10),
    netWeightKg: 10000,
    agreedPricePerKg: 0.50,
    moisturePercentage: 12.0,
    qualityGrade: QualityGrade.FAQ,
    weighbridgeTicketId: null
  };

  inspectReq: InspectHarvestLotRequest = {
    moisturePercentage: 11.5,
    qualityGrade: QualityGrade.GradeA,
    qualityInspectorRemarks: ''
  };

  allocateReq: AllocateHarvestLotStorageRequest = {
    storageBinId: ''
  };

  newMandiPrice: RecordMandiPriceRequest = {
    mandiMarketName: '',
    state: '',
    commodityId: '',
    qualityGrade: QualityGrade.GradeA,
    priceDate: new Date().toISOString().substring(0, 10),
    minPricePerQuintal: 5000,
    maxPricePerQuintal: 5500,
    modalPricePerQuintal: 5250,
    arrivalsQuantityMT: 200
  };

  newWeighbridge: CreateWeighbridgeTicketRequest = {
    vehicleNumber: '',
    driverName: '',
    grossWeightKg: 25000,
    tareWeightKg: 7000,
    weighmasterName: '',
    ticketTime: new Date().toISOString().substring(0, 16)
  };

  newSeason: CreateCropSeasonRequest = {
    seasonName: '',
    seasonType: SeasonType.Kharif,
    year: new Date().getFullYear(),
    startDate: new Date().toISOString().substring(0, 10),
    endDate: new Date(Date.now() + 120 * 86400000).toISOString().substring(0, 10)
  };

  ngOnInit(): void {
    this.loadAllData();
  }

  loadAllData(): void {
    this.loadHarvestLots();
    this.loadMandiPrices();
    this.loadWeighbridgeTickets();
    this.loadSeasons();
    this.loadCommodities();
    this.loadStorageBins();
  }

  loadHarvestLots(): void {
    this.agriService.getHarvestLots().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.harvestLots.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load harvest lots.')
    });
  }

  loadMandiPrices(): void {
    this.agriService.getMandiPrices().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.mandiPrices.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load mandi prices.')
    });
  }

  loadWeighbridgeTickets(): void {
    this.agriService.getWeighbridgeTickets().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.weighbridgeTickets.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load weighbridge tickets.')
    });
  }

  loadSeasons(): void {
    this.agriService.getSeasons().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.seasons.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load crop seasons.')
    });
  }

  loadCommodities(): void {
    this.agriService.getCommodities().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.commodities.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load commodities.')
    });
  }

  loadStorageBins(): void {
    this.agriService.getStorageBins().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.storageBins.set(res.data);
        }
      }
    });
  }

  filteredLots(): HarvestLotDto[] {
    return this.harvestLots().filter(l => {
      const matchSearch =
        !this.lotSearch ||
        l.lotNumber.toLowerCase().includes(this.lotSearch.toLowerCase()) ||
        l.farmerName.toLowerCase().includes(this.lotSearch.toLowerCase()) ||
        l.commodityName.toLowerCase().includes(this.lotSearch.toLowerCase()) ||
        l.cropSeasonName.toLowerCase().includes(this.lotSearch.toLowerCase());

      const matchStatus = this.lotStatusFilter === null || l.status === this.lotStatusFilter;

      return matchSearch && matchStatus;
    });
  }

  // Metrics
  getTotalIntakeWeightKg(): number {
    return this.harvestLots().reduce((acc, curr) => acc + curr.netWeightKg, 0);
  }

  getTotalIntakeWeightMT(): number {
    return this.getTotalIntakeWeightKg() / 1000;
  }

  getTotalProcurementValue(): number {
    return this.harvestLots().reduce((acc, curr) => acc + curr.totalProcurementAmount, 0);
  }

  getInspectedLotsCount(): number {
    return this.harvestLots().filter(l => l.status !== LotStatus.Received).length;
  }

  getActiveSeasonsCount(): number {
    return this.seasons().filter(s => s.isActive).length;
  }

  // Modals Opening
  openCreateHarvestLotModal(): void {
    const defaultSeason = this.seasons()[0]?.id || '';
    const defaultCommodity = this.commodities()[0]?.id || '';
    this.newLot = {
      cropSeasonId: defaultSeason,
      commodityId: defaultCommodity,
      farmerPartyId: '00000000-0000-0000-0000-000000000001',
      farmerName: '',
      harvestDate: new Date().toISOString().substring(0, 10),
      netWeightKg: 10000,
      agreedPricePerKg: 0.50,
      moisturePercentage: 12.0,
      qualityGrade: QualityGrade.FAQ,
      weighbridgeTicketId: null
    };
    this.showCreateLotModal = true;
  }

  openInspectModal(lot: HarvestLotDto): void {
    this.activeLotAction = lot;
    this.inspectReq = {
      moisturePercentage: lot.moisturePercentage || 11.5,
      qualityGrade: lot.qualityGrade || QualityGrade.GradeA,
      qualityInspectorRemarks: ''
    };
    this.showInspectModal = true;
  }

  openAllocateModal(lot: HarvestLotDto): void {
    this.activeLotAction = lot;
    this.allocateReq = {
      storageBinId: this.storageBins()[0]?.id || ''
    };
    this.showAllocateModal = true;
  }

  openRecordMandiPriceModal(): void {
    this.newMandiPrice = {
      mandiMarketName: '',
      state: '',
      commodityId: this.commodities()[0]?.id || '',
      qualityGrade: QualityGrade.GradeA,
      priceDate: new Date().toISOString().substring(0, 10),
      minPricePerQuintal: 5000,
      maxPricePerQuintal: 5500,
      modalPricePerQuintal: 5250,
      arrivalsQuantityMT: 200
    };
    this.showMandiPriceModal = true;
  }

  openCreateWeighbridgeModal(): void {
    this.newWeighbridge = {
      vehicleNumber: '',
      driverName: '',
      grossWeightKg: 25000,
      tareWeightKg: 7000,
      weighmasterName: '',
      ticketTime: new Date().toISOString().substring(0, 16)
    };
    this.showWeighbridgeModal = true;
  }

  openCreateSeasonModal(): void {
    this.newSeason = {
      seasonName: '',
      seasonType: SeasonType.Kharif,
      year: new Date().getFullYear(),
      startDate: new Date().toISOString().substring(0, 10),
      endDate: new Date(Date.now() + 120 * 86400000).toISOString().substring(0, 10)
    };
    this.showSeasonModal = true;
  }

  // Saves
  saveHarvestLot(): void {
    if (!this.newLot.cropSeasonId || !this.newLot.commodityId || !this.newLot.farmerName || !this.newLot.netWeightKg) {
      this.toastService.warning('Season, commodity, farmer name, and weight are required.');
      return;
    }
    this.agriService.createHarvestLot(this.newLot).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Harvest lot received successfully.');
          this.showCreateLotModal = false;
          this.loadHarvestLots();
        }
      },
      error: err => this.toastService.error('Failed to receive harvest lot.')
    });
  }

  submitInspection(): void {
    if (!this.activeLotAction) return;
    this.agriService.inspectLotQuality(this.activeLotAction.id, this.inspectReq).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Lot quality inspection recorded.');
          this.showInspectModal = false;
          this.loadHarvestLots();
        }
      },
      error: err => this.toastService.error('Failed to record quality inspection.')
    });
  }

  submitAllocation(): void {
    if (!this.activeLotAction || !this.allocateReq.storageBinId) {
      this.toastService.warning('Please select a storage bin.');
      return;
    }
    this.agriService.allocateStorage(this.activeLotAction.id, this.allocateReq).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Lot allocated to storage silo successfully.');
          this.showAllocateModal = false;
          this.loadHarvestLots();
          this.loadStorageBins();
        }
      },
      error: err => this.toastService.error('Failed to allocate storage bin.')
    });
  }

  markProcessed(id: string): void {
    this.agriService.markLotProcessed(id).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Lot marked as processed.');
          this.loadHarvestLots();
        }
      },
      error: err => this.toastService.error('Failed to mark lot as processed.')
    });
  }

  markDispatched(id: string): void {
    this.agriService.markLotDispatched(id).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Lot marked as dispatched.');
          this.loadHarvestLots();
        }
      },
      error: err => this.toastService.error('Failed to mark lot as dispatched.')
    });
  }

  saveMandiPrice(): void {
    if (!this.newMandiPrice.mandiMarketName || !this.newMandiPrice.commodityId || !this.newMandiPrice.modalPricePerQuintal) {
      this.toastService.warning('Mandi name, commodity, and modal price are required.');
      return;
    }
    this.agriService.recordMandiPrice(this.newMandiPrice).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Mandi price benchmark logged.');
          this.showMandiPriceModal = false;
          this.loadMandiPrices();
        }
      },
      error: err => this.toastService.error('Failed to record mandi price.')
    });
  }

  saveWeighbridgeTicket(): void {
    if (!this.newWeighbridge.vehicleNumber || !this.newWeighbridge.driverName || !this.newWeighbridge.grossWeightKg) {
      this.toastService.warning('Vehicle number, driver, and gross weight are required.');
      return;
    }
    this.agriService.createWeighbridgeTicket(this.newWeighbridge).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Weighbridge ticket generated.');
          this.showWeighbridgeModal = false;
          this.loadWeighbridgeTickets();
        }
      },
      error: err => this.toastService.error('Failed to generate weighbridge ticket.')
    });
  }

  saveSeason(): void {
    if (!this.newSeason.seasonName || !this.newSeason.startDate || !this.newSeason.endDate) {
      this.toastService.warning('Season name, start date, and end date are required.');
      return;
    }
    this.agriService.createSeason(this.newSeason).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Crop season created successfully.');
          this.showSeasonModal = false;
          this.loadSeasons();
        }
      },
      error: err => this.toastService.error('Failed to create season.')
    });
  }

  setSeasonActive(id: string, isActive: boolean): void {
    this.agriService.setSeasonActive(id, isActive).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success(`Season ${isActive ? 'activated' : 'closed'} successfully.`);
          this.loadSeasons();
        }
      },
      error: err => this.toastService.error('Failed to update season status.')
    });
  }

  // Display Helpers
  getQualityGradeName(grade: QualityGrade): string {
    switch (grade) {
      case QualityGrade.GradeA: return 'Grade A (Premium)';
      case QualityGrade.GradeB: return 'Grade B (Standard)';
      case QualityGrade.GradeC: return 'Grade C (Commercial)';
      case QualityGrade.FAQ: return 'FAQ (Fair Avg Quality)';
      case QualityGrade.Rejected: return 'Rejected';
      default: return 'Grade A';
    }
  }

  getGradeBadgeClass(grade: QualityGrade): string {
    switch (grade) {
      case QualityGrade.GradeA: return 'badge-grade-a';
      case QualityGrade.GradeB: return 'badge-grade-b';
      case QualityGrade.GradeC: return 'badge-grade-c';
      case QualityGrade.FAQ: return 'badge-grade-faq';
      case QualityGrade.Rejected: return 'badge-grade-rejected';
      default: return 'badge-grade-faq';
    }
  }

  getLotStatusName(status: LotStatus): string {
    switch (status) {
      case LotStatus.Received: return 'Received';
      case LotStatus.QualityInspected: return 'Inspected';
      case LotStatus.InStorage: return 'In Storage';
      case LotStatus.Processed: return 'Processed';
      case LotStatus.Dispatched: return 'Dispatched';
      default: return 'Unknown';
    }
  }

  getLotStatusClass(status: LotStatus): string {
    switch (status) {
      case LotStatus.Received: return 'badge-received';
      case LotStatus.QualityInspected: return 'badge-inspected';
      case LotStatus.InStorage: return 'badge-instorage';
      case LotStatus.Processed: return 'badge-processed';
      case LotStatus.Dispatched: return 'badge-dispatched';
      default: return '';
    }
  }

  getSeasonTypeName(type: SeasonType): string {
    switch (type) {
      case SeasonType.Kharif: return 'Kharif (Monsoon)';
      case SeasonType.Rabi: return 'Rabi (Winter)';
      case SeasonType.Zaid: return 'Zaid (Summer)';
      case SeasonType.Spring: return 'Spring';
      case SeasonType.Summer: return 'Summer';
      case SeasonType.Autumn: return 'Autumn';
      default: return 'Crop Season';
    }
  }
}
