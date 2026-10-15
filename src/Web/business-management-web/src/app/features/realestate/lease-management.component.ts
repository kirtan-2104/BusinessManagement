import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RealEstateService } from '../../core/services/realestate.service';
import { ToastService } from '../../core/services/toast.service';
import {
  LeaseAgreementDto,
  PropertyDto,
  PropertyUnitDto,
  CreateLeaseRequest,
  TerminateLeaseRequest,
  GenerateRentRollRequest,
  RentRollGenerationResultDto,
  MaintenanceRequestDto,
  CreateMaintenanceRequest,
  UpdateMaintenanceStatusRequest,
  UtilityMeterReadingDto,
  LogUtilityReadingRequest,
  LeaseStatus,
  MaintenancePriority,
  MaintenanceStatus,
  UtilityType,
  UnitStatus
} from '../../core/models/realestate.models';

@Component({
  selector: 'app-lease-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="leases-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">📜</span>
            <div>
              <h1 class="page-title">Lease Management & Operations</h1>
              <p class="page-subtitle">Automate recurring rent rolls, tenant billing, maintenance work orders, and utility meters</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="refreshCurrentTab()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button *ngIf="activeTab === 'leases'" class="btn btn-success" (click)="openRentRollModal()">
            <span class="icon">⚡</span> Run Rent Roll
          </button>
          <button *ngIf="activeTab === 'leases'" class="btn btn-primary" (click)="openNewLeaseModal()">
            <span class="icon">➕</span> New Lease
          </button>
          <button *ngIf="activeTab === 'maintenance'" class="btn btn-primary" (click)="openNewMaintenanceModal()">
            <span class="icon">➕</span> New Ticket
          </button>
          <button *ngIf="activeTab === 'utilities'" class="btn btn-primary" (click)="openLogMeterModal()">
            <span class="icon">➕</span> Log Reading
          </button>
        </div>
      </header>

      <!-- NAVIGATION TABS -->
      <div class="tabs-nav">
        <button
          class="tab-btn"
          [class.active]="activeTab === 'leases'"
          (click)="switchTab('leases')">
          <span>📜 Leases & Rent Roll ({{ leases().length }})</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'maintenance'"
          (click)="switchTab('maintenance')">
          <span>🛠️ Maintenance Tickets ({{ maintenanceTickets().length }})</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'utilities'"
          (click)="switchTab('utilities')">
          <span>⚡ Utility Metering ({{ utilityReadings().length }})</span>
        </button>
      </div>

      <!-- TAB 1: LEASES & RENT ROLL -->
      <div class="tab-content" *ngIf="activeTab === 'leases'">
        <!-- METRIC CARDS -->
        <div class="stats-row">
          <div class="stat-card stat-success">
            <span class="stat-label">Active Leases</span>
            <span class="stat-value">{{ getActiveLeasesCount() }}</span>
            <span class="stat-desc">Contracted tenants</span>
          </div>
          <div class="stat-card stat-info">
            <span class="stat-label">Monthly Rent Roll</span>
            <span class="stat-value">\${{ getTotalMonthlyRent() | number:'1.2-2' }}</span>
            <span class="stat-desc">Gross monthly billings</span>
          </div>
          <div class="stat-card stat-primary">
            <span class="stat-label">Security Deposits</span>
            <span class="stat-value">\${{ getTotalSecurityDeposits() | number:'1.2-2' }}</span>
            <span class="stat-desc">Held escrow reserves</span>
          </div>
          <div class="stat-card stat-warning">
            <span class="stat-label">Annual Run Rate</span>
            <span class="stat-value">\${{ (getTotalMonthlyRent() * 12) | number:'1.2-2' }}</span>
            <span class="stat-desc">Projected lease revenues</span>
          </div>
        </div>

        <!-- RENT ROLL BANNER IF PROCESSED -->
        <div class="alert alert-success" *ngIf="lastRentRollResult as res">
          <div class="alert-content">
            <span class="alert-icon">🎉</span>
            <div>
              <strong>Rent Roll Executed Successfully!</strong>
              <p>{{ res.summaryMemo }} ({{ res.generatedInvoicesCount }} sales invoices created totaling \${{ res.totalBilledAmount | number:'1.2-2' }}).</p>
            </div>
          </div>
          <button class="btn-close-sm" (click)="lastRentRollResult = null">✕</button>
        </div>

        <!-- LEASES TABLE -->
        <div class="table-card">
          <div class="table-card-header">
            <h3>Lease Agreements</h3>
            <div class="search-box-sm">
              <input type="text" placeholder="Filter by tenant or property..." [(ngModel)]="leaseFilterQuery" />
            </div>
          </div>

          <div class="table-responsive" *ngIf="filteredLeases().length > 0; else noLeases">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Lease #</th>
                  <th>Property & Unit</th>
                  <th>Tenant Name</th>
                  <th>Lease Term</th>
                  <th>Monthly Rent</th>
                  <th>Escalation</th>
                  <th>Deposit</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let l of filteredLeases()">
                  <td class="font-bold text-accent">{{ l.leaseNumber }}</td>
                  <td>
                    <div class="prop-unit-cell">
                      <span class="cell-prop">{{ l.propertyName }}</span>
                      <span class="cell-unit badge-info">{{ l.unitNumber }}</span>
                    </div>
                  </td>
                  <td class="font-bold">{{ l.tenantName }}</td>
                  <td class="text-sm">
                    {{ l.startDate | date:'mediumDate' }} — {{ l.endDate | date:'mediumDate' }}
                  </td>
                  <td class="font-bold text-success">\${{ l.monthlyRentAmount | number:'1.2-2' }}</td>
                  <td>{{ l.escalationPercentage }}% / yr</td>
                  <td>
                    <span class="badge" [class.badge-success]="l.depositReceived" [class.badge-secondary]="!l.depositReceived">
                      {{ l.depositReceived ? 'Received ($' + (l.securityDepositAmount | number:'1.0-0') + ')' : 'Pending' }}
                    </span>
                  </td>
                  <td>
                    <span class="status-pill status-{{ getLeaseStatusName(l.status).toLowerCase() }}">
                      {{ getLeaseStatusName(l.status) }}
                    </span>
                  </td>
                  <td>
                    <div class="actions-group">
                      <button class="btn-icon" title="View Rent Schedule" (click)="openScheduleModal(l)">
                        📅
                      </button>
                      <button *ngIf="l.status === LeaseStatus.Active" class="btn-icon text-danger" title="Terminate Lease" (click)="openTerminateModal(l)">
                        ⛔
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <ng-template #noLeases>
            <div class="empty-state">
              <span class="empty-icon">📜</span>
              <h4>No Leases Found</h4>
              <p>Execute your first tenancy contract by clicking "New Lease".</p>
            </div>
          </ng-template>
        </div>
      </div>

      <!-- TAB 2: MAINTENANCE WORK ORDERS -->
      <div class="tab-content" *ngIf="activeTab === 'maintenance'">
        <div class="stats-row">
          <div class="stat-card stat-warning">
            <span class="stat-label">Reported Tickets</span>
            <span class="stat-value">{{ getTicketsCountByStatus(MaintenanceStatus.Reported) }}</span>
            <span class="stat-desc">Awaiting contractor dispatch</span>
          </div>
          <div class="stat-card stat-info">
            <span class="stat-label">In Progress</span>
            <span class="stat-value">{{ getTicketsCountByStatus(MaintenanceStatus.InProgress) }}</span>
            <span class="stat-desc">Active repair work</span>
          </div>
          <div class="stat-card stat-success">
            <span class="stat-label">Completed Work</span>
            <span class="stat-value">{{ getTicketsCountByStatus(MaintenanceStatus.Completed) }}</span>
            <span class="stat-desc">Resolved tickets</span>
          </div>
          <div class="stat-card stat-danger">
            <span class="stat-label">Emergency Priority</span>
            <span class="stat-value">{{ getEmergencyTicketsCount() }}</span>
            <span class="stat-desc">Critical infrastructure</span>
          </div>
        </div>

        <div class="table-card">
          <div class="table-card-header">
            <h3>Maintenance & Work Orders</h3>
            <div class="filter-pills-sm">
              <button class="filter-pill" [class.active]="maintenanceStatusFilter === null" (click)="maintenanceStatusFilter = null">All</button>
              <button class="filter-pill" [class.active]="maintenanceStatusFilter === MaintenanceStatus.Reported" (click)="maintenanceStatusFilter = MaintenanceStatus.Reported">Reported</button>
              <button class="filter-pill" [class.active]="maintenanceStatusFilter === MaintenanceStatus.InProgress" (click)="maintenanceStatusFilter = MaintenanceStatus.InProgress">In Progress</button>
              <button class="filter-pill" [class.active]="maintenanceStatusFilter === MaintenanceStatus.Completed" (click)="maintenanceStatusFilter = MaintenanceStatus.Completed">Completed</button>
            </div>
          </div>

          <div class="table-responsive" *ngIf="filteredTickets().length > 0; else noTickets">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Ticket #</th>
                  <th>Priority</th>
                  <th>Property / Unit</th>
                  <th>Issue Details</th>
                  <th>Tenant</th>
                  <th>Est. Cost</th>
                  <th>Actual Cost</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let t of filteredTickets()">
                  <td class="font-bold text-accent">{{ t.ticketNumber }}</td>
                  <td>
                    <span class="priority-badge priority-{{ getPriorityName(t.priority).toLowerCase() }}">
                      {{ getPriorityName(t.priority) }}
                    </span>
                  </td>
                  <td>
                    <div class="prop-unit-cell">
                      <span>{{ t.propertyName }}</span>
                      <span class="badge-info text-xs">{{ t.unitNumber }}</span>
                    </div>
                  </td>
                  <td>
                    <div class="issue-cell">
                      <strong class="issue-title">{{ t.title }}</strong>
                      <span class="issue-desc">{{ t.description }}</span>
                    </div>
                  </td>
                  <td>{{ t.tenantName || 'Building Shared' }}</td>
                  <td>\${{ t.estimatedCost | number:'1.2-2' }}</td>
                  <td class="font-bold" [class.text-success]="t.actualCost > 0">
                    {{ t.actualCost > 0 ? ('$' + (t.actualCost | number:'1.2-2')) : '—' }}
                  </td>
                  <td>
                    <span class="status-pill status-{{ getMaintenanceStatusName(t.status).toLowerCase() }}">
                      {{ getMaintenanceStatusName(t.status) }}
                    </span>
                  </td>
                  <td>
                    <div class="actions-group">
                      <button *ngIf="t.status === MaintenanceStatus.Reported" class="btn-action-sm btn-info" (click)="startWorkOrder(t)">
                        Start
                      </button>
                      <button *ngIf="t.status === MaintenanceStatus.InProgress" class="btn-action-sm btn-success" (click)="openCompleteTicketModal(t)">
                        Resolve
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <ng-template #noTickets>
            <div class="empty-state">
              <span class="empty-icon">🛠️</span>
              <h4>No Maintenance Tickets</h4>
              <p>Everything in the facility is operating smoothly.</p>
            </div>
          </ng-template>
        </div>
      </div>

      <!-- TAB 3: UTILITY METER READINGS -->
      <div class="tab-content" *ngIf="activeTab === 'utilities'">
        <div class="table-card">
          <div class="table-card-header">
            <h3>Utility Sub-Meter Consumption & Billing</h3>
            <button class="btn btn-sm btn-primary" (click)="openLogMeterModal()">
              <span>➕ Log Meter Reading</span>
            </button>
          </div>

          <div class="table-responsive" *ngIf="utilityReadings().length > 0; else noReadings">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Property</th>
                  <th>Unit</th>
                  <th>Utility</th>
                  <th>Reading Date</th>
                  <th>Previous</th>
                  <th>Current</th>
                  <th>Consumption</th>
                  <th>Rate / Unit</th>
                  <th>Total Cost</th>
                  <th>Invoiced</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let u of utilityReadings()">
                  <td class="font-bold">{{ u.propertyName }}</td>
                  <td><span class="badge-info">{{ u.unitNumber }}</span></td>
                  <td>
                    <span class="utility-tag utility-{{ getUtilityTypeName(u.utilityType).toLowerCase() }}">
                      {{ getUtilityTypeName(u.utilityType) }}
                    </span>
                  </td>
                  <td>{{ u.readingDate | date:'mediumDate' }}</td>
                  <td>{{ u.previousReading | number:'1.2-2' }}</td>
                  <td>{{ u.currentReading | number:'1.2-2' }}</td>
                  <td class="font-bold text-accent">{{ u.consumptionUnits | number:'1.2-2' }}</td>
                  <td>\${{ u.ratePerUnit | number:'1.3-3' }}</td>
                  <td class="font-bold text-success">\${{ u.totalUtilityCost | number:'1.2-2' }}</td>
                  <td>
                    <span class="badge" [class.badge-success]="u.isInvoiced" [class.badge-secondary]="!u.isInvoiced">
                      {{ u.isInvoiced ? 'Invoiced' : 'Pending Rent Roll' }}
                    </span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <ng-template #noReadings>
            <div class="empty-state">
              <span class="empty-icon">⚡</span>
              <h4>No Meter Readings Logged</h4>
              <p>Record monthly sub-meter electricity, water, or HVAC consumption.</p>
            </div>
          </ng-template>
        </div>
      </div>

      <!-- MODAL: RUN RENT ROLL -->
      <div class="modal-backdrop" *ngIf="showRentRollModal">
        <div class="modal-content modal-sm">
          <div class="modal-header">
            <h2>Run Monthly Rent Roll</h2>
            <button class="btn-close" (click)="showRentRollModal = false">✕</button>
          </div>
          <div class="modal-body">
            <p class="modal-explainer">
              Generate sales invoices for all recurring rent schedule items, utilities, and tenant maintenance chargebacks up to the cutoff date.
            </p>
            <div class="form-group">
              <label>Billing Cutoff Date *</label>
              <input type="date" class="form-control" [(ngModel)]="rentRollCutoffDate" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showRentRollModal = false">Cancel</button>
            <button class="btn btn-success" (click)="executeRentRoll()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Generating Invoices...' : '⚡ Generate Rent Roll Invoices' }}
            </button>
          </div>
        </div>
      </div>

      <!-- MODAL: NEW LEASE AGREEMENT -->
      <div class="modal-backdrop" *ngIf="showNewLeaseModal">
        <div class="modal-content">
          <div class="modal-header">
            <h2>Create New Lease Agreement</h2>
            <button class="btn-close" (click)="showNewLeaseModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Select Property *</label>
                <select class="form-control" [(ngModel)]="selectedPropertyIdForLease" (change)="onPropertySelectedForLease()">
                  <option [ngValue]="null">-- Select Property --</option>
                  <option *ngFor="let p of properties()" [ngValue]="p.id">{{ p.name }} ({{ p.propertyCode }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Select Available Unit *</label>
                <select class="form-control" [(ngModel)]="newLease.unitId" (change)="onUnitSelectedForLease()">
                  <option value="">-- Select Unit --</option>
                  <option *ngFor="let u of availableUnitsForSelectedProperty()" [value]="u.id">
                    {{ u.unitNumber }} (Floor {{ u.floorNumber }}, \${{ u.baseRentAmount }}/mo)
                  </option>
                </select>
              </div>
              <div class="form-group full-width">
                <label>Tenant Name / Company *</label>
                <input type="text" class="form-control" [(ngModel)]="newLease.tenantName" placeholder="e.g. Apex Global Logistics Inc" />
              </div>
              <div class="form-group">
                <label>Start Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newLeaseStartDate" />
              </div>
              <div class="form-group">
                <label>End Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newLeaseEndDate" />
              </div>
              <div class="form-group">
                <label>Monthly Rent Amount ($) *</label>
                <input type="number" class="form-control" [(ngModel)]="newLease.monthlyRentAmount" />
              </div>
              <div class="form-group">
                <label>Security Deposit ($) *</label>
                <input type="number" class="form-control" [(ngModel)]="newLease.securityDepositAmount" />
              </div>
              <div class="form-group">
                <label>Annual Escalation Rate (%)</label>
                <input type="number" class="form-control" [(ngModel)]="newLease.escalationPercentage" placeholder="5" />
              </div>
              <div class="form-group">
                <label>Billing Day of Month (1-28)</label>
                <input type="number" class="form-control" min="1" max="28" [(ngModel)]="newLease.billingCycleDay" />
              </div>
              <div class="form-group full-width checkbox-row">
                <label class="checkbox-label">
                  <input type="checkbox" [(ngModel)]="newLease.depositReceived" />
                  <span>Security deposit already received into escrow account</span>
                </label>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showNewLeaseModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveNewLease()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Activating Lease...' : 'Sign & Activate Lease' }}
            </button>
          </div>
        </div>
      </div>

      <!-- MODAL: SCHEDULE ITEMS -->
      <div class="modal-backdrop" *ngIf="showScheduleModal && activeLeaseForSchedule">
        <div class="modal-content">
          <div class="modal-header">
            <h2>Rent Schedule: {{ activeLeaseForSchedule.leaseNumber }}</h2>
            <button class="btn-close" (click)="showScheduleModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="schedule-summary">
              <div>Tenant: <strong>{{ activeLeaseForSchedule.tenantName }}</strong></div>
              <div>Property: <strong>{{ activeLeaseForSchedule.propertyName }}</strong> ({{ activeLeaseForSchedule.unitNumber }})</div>
              <div>Monthly: <strong>\${{ activeLeaseForSchedule.monthlyRentAmount | number:'1.2-2' }}</strong></div>
            </div>
            <table class="data-table">
              <thead>
                <tr>
                  <th>Period</th>
                  <th>Due Date</th>
                  <th>Rent</th>
                  <th>Utility</th>
                  <th>Maint.</th>
                  <th>Total Due</th>
                  <th>Invoiced</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let s of activeLeaseForSchedule.scheduleItems">
                  <td>{{ s.periodStartDate | date:'shortDate' }} - {{ s.periodEndDate | date:'shortDate' }}</td>
                  <td class="font-bold">{{ s.dueDate | date:'mediumDate' }}</td>
                  <td>\${{ s.rentAmount | number:'1.2-2' }}</td>
                  <td>\${{ s.utilityAmount | number:'1.2-2' }}</td>
                  <td>\${{ s.maintenanceAmount | number:'1.2-2' }}</td>
                  <td class="font-bold text-success">\${{ s.totalAmount | number:'1.2-2' }}</td>
                  <td>
                    <span class="badge" [class.badge-success]="s.isInvoiced" [class.badge-secondary]="!s.isInvoiced">
                      {{ s.isInvoiced ? 'Yes' : 'Unbilled' }}
                    </span>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showScheduleModal = false">Close</button>
          </div>
        </div>
      </div>

      <!-- MODAL: COMPLETE TICKET -->
      <div class="modal-backdrop" *ngIf="showCompleteTicketModal && ticketToComplete">
        <div class="modal-content modal-sm">
          <div class="modal-header">
            <h2>Complete Maintenance Ticket</h2>
            <button class="btn-close" (click)="showCompleteTicketModal = false">✕</button>
          </div>
          <div class="modal-body">
            <p><strong>{{ ticketToComplete.ticketNumber }}</strong>: {{ ticketToComplete.title }}</p>
            <div class="form-group">
              <label>Actual Incurred Cost ($) *</label>
              <input type="number" class="form-control" [(ngModel)]="completionActualCost" />
            </div>
            <div class="form-group">
              <label>Resolution Notes</label>
              <textarea class="form-control" rows="3" [(ngModel)]="completionResolutionNotes" placeholder="Summary of repairs performed..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCompleteTicketModal = false">Cancel</button>
            <button class="btn btn-success" (click)="confirmCompleteTicket()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Closing...' : 'Mark Completed' }}
            </button>
          </div>
        </div>
      </div>

      <!-- MODAL: LOG METER READING -->
      <div class="modal-backdrop" *ngIf="showLogMeterModal">
        <div class="modal-content modal-sm">
          <div class="modal-header">
            <h2>Log Utility Meter Reading</h2>
            <button class="btn-close" (click)="showLogMeterModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group full-width">
                <label>Select Property *</label>
                <select class="form-control" [(ngModel)]="selectedPropertyIdForMeter" (change)="onPropertySelectedForMeter()">
                  <option [ngValue]="null">-- Select Property --</option>
                  <option *ngFor="let p of properties()" [ngValue]="p.id">{{ p.name }}</option>
                </select>
              </div>
              <div class="form-group full-width">
                <label>Select Unit *</label>
                <select class="form-control" [(ngModel)]="meterReadingRequest.unitId">
                  <option value="">-- Select Unit --</option>
                  <option *ngFor="let u of unitsForSelectedMeterProperty()" [value]="u.id">
                    {{ u.unitNumber }} (Floor {{ u.floorNumber }})
                  </option>
                </select>
              </div>
              <div class="form-group">
                <label>Utility Type *</label>
                <select class="form-control" [(ngModel)]="meterReadingRequest.utilityType">
                  <option [ngValue]="UtilityType.Electricity">Electricity (kWh)</option>
                  <option [ngValue]="UtilityType.Water">Water (Gal/m³)</option>
                  <option [ngValue]="UtilityType.Gas">Gas</option>
                  <option [ngValue]="UtilityType.HVAC">HVAC BTUs</option>
                </select>
              </div>
              <div class="form-group">
                <label>Reading Date *</label>
                <input type="date" class="form-control" [(ngModel)]="meterReadingDate" />
              </div>
              <div class="form-group">
                <label>Previous Reading *</label>
                <input type="number" class="form-control" [(ngModel)]="meterReadingRequest.previousReading" />
              </div>
              <div class="form-group">
                <label>Current Reading *</label>
                <input type="number" class="form-control" [(ngModel)]="meterReadingRequest.currentReading" />
              </div>
              <div class="form-group full-width">
                <label>Rate Per Unit ($) *</label>
                <input type="number" step="0.01" class="form-control" [(ngModel)]="meterReadingRequest.ratePerUnit" />
              </div>
            </div>
            <div class="calc-preview" *ngIf="meterReadingRequest.currentReading >= meterReadingRequest.previousReading">
              Consumption: <strong>{{ meterReadingRequest.currentReading - meterReadingRequest.previousReading | number:'1.2-2' }}</strong> |
              Est. Cost: <strong>\${{ ((meterReadingRequest.currentReading - meterReadingRequest.previousReading) * meterReadingRequest.ratePerUnit) | number:'1.2-2' }}</strong>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showLogMeterModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveMeterReading()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Saving...' : 'Record Reading' }}
            </button>
          </div>
        </div>
      </div>

      <!-- MODAL: NEW MAINTENANCE TICKET -->
      <div class="modal-backdrop" *ngIf="showNewMaintenanceModal">
        <div class="modal-content modal-sm">
          <div class="modal-header">
            <h2>Create Maintenance Ticket</h2>
            <button class="btn-close" (click)="showNewMaintenanceModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group full-width">
                <label>Select Property *</label>
                <select class="form-control" [(ngModel)]="selectedPropertyIdForTicket" (change)="onPropertySelectedForTicket()">
                  <option [ngValue]="null">-- Select Property --</option>
                  <option *ngFor="let p of properties()" [ngValue]="p.id">{{ p.name }}</option>
                </select>
              </div>
              <div class="form-group full-width">
                <label>Select Unit *</label>
                <select class="form-control" [(ngModel)]="newTicket.unitId">
                  <option value="">-- Select Unit --</option>
                  <option *ngFor="let u of unitsForSelectedTicketProperty()" [value]="u.id">
                    {{ u.unitNumber }} (Floor {{ u.floorNumber }})
                  </option>
                </select>
              </div>
              <div class="form-group full-width">
                <label>Issue Title *</label>
                <input type="text" class="form-control" [(ngModel)]="newTicket.title" placeholder="e.g. HVAC Thermostat Sensor Replacement" />
              </div>
              <div class="form-group">
                <label>Priority</label>
                <select class="form-control" [(ngModel)]="newTicket.priority">
                  <option [ngValue]="MaintenancePriority.Low">Low</option>
                  <option [ngValue]="MaintenancePriority.Medium">Medium</option>
                  <option [ngValue]="MaintenancePriority.High">High</option>
                  <option [ngValue]="MaintenancePriority.Emergency">Emergency</option>
                </select>
              </div>
              <div class="form-group">
                <label>Estimated Cost ($)</label>
                <input type="number" class="form-control" [(ngModel)]="newTicket.estimatedCost" />
              </div>
              <div class="form-group full-width">
                <label>Detailed Description</label>
                <textarea class="form-control" rows="3" [(ngModel)]="newTicket.description" placeholder="Location, symptoms, access instructions..."></textarea>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showNewMaintenanceModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveMaintenanceTicket()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Creating...' : 'Dispatch Ticket' }}
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .leases-container {
      padding: 1.5rem;
      max-width: 1400px;
      margin: 0 auto;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
      border-bottom: 1px solid var(--border-color, #27272a);
      padding-bottom: 1.25rem;
    }

    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 1rem;
    }

    .module-icon {
      font-size: 2.25rem;
      background: rgba(14, 165, 233, 0.15);
      border: 1px solid rgba(14, 165, 233, 0.3);
      padding: 0.5rem 0.75rem;
      border-radius: 12px;
    }

    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      margin: 0 0 0.25rem 0;
      color: var(--text-main, #f8fafc);
    }

    .page-subtitle {
      font-size: 0.9rem;
      color: var(--text-muted, #94a3b8);
      margin: 0;
    }

    .header-actions {
      display: flex;
      gap: 0.75rem;
    }

    /* TABS */
    .tabs-nav {
      display: flex;
      gap: 0.75rem;
      margin-bottom: 1.5rem;
      border-bottom: 1px solid var(--border-color, #27272a);
      padding-bottom: 0.5rem;
    }

    .tab-btn {
      background: transparent;
      border: none;
      color: var(--text-muted, #94a3b8);
      font-size: 0.95rem;
      font-weight: 600;
      padding: 0.6rem 1.25rem;
      border-radius: 8px;
      cursor: pointer;
      transition: all 0.2s;
    }

    .tab-btn:hover {
      color: #fff;
      background: rgba(255, 255, 255, 0.05);
    }

    .tab-btn.active {
      color: #38bdf8;
      background: rgba(14, 165, 233, 0.15);
    }

    /* STATS */
    .stats-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 1.25rem;
      margin-bottom: 1.75rem;
    }

    .stat-card {
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 12px;
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
    }

    .stat-label {
      font-size: 0.8rem;
      font-weight: 600;
      text-transform: uppercase;
      color: var(--text-muted, #94a3b8);
      margin-bottom: 0.5rem;
    }

    .stat-value {
      font-size: 1.75rem;
      font-weight: 700;
      color: #fff;
      margin-bottom: 0.25rem;
    }

    .stat-desc {
      font-size: 0.8rem;
      color: var(--text-muted, #94a3b8);
    }

    .stat-info { border-left: 4px solid #38bdf8; }
    .stat-success { border-left: 4px solid #34d399; }
    .stat-warning { border-left: 4px solid #fbbf24; }
    .stat-danger { border-left: 4px solid #f87171; }
    .stat-primary { border-left: 4px solid #818cf8; }

    /* ALERT BANNER */
    .alert-success {
      background: rgba(52, 211, 153, 0.15);
      border: 1px solid rgba(52, 211, 153, 0.3);
      border-radius: 10px;
      padding: 1rem 1.25rem;
      margin-bottom: 1.5rem;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .alert-content {
      display: flex;
      align-items: center;
      gap: 0.75rem;
    }

    .alert-icon { font-size: 1.5rem; }
    .alert-content strong { color: #34d399; }
    .alert-content p { margin: 0.25rem 0 0 0; color: #e2e8f0; font-size: 0.9rem; }
    .btn-close-sm { background: transparent; border: none; color: #94a3b8; cursor: pointer; }

    /* TABLE CARD */
    .table-card {
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 12px;
      padding: 1.5rem;
      box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.2);
    }

    .table-card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.25rem;
    }

    .table-card-header h3 {
      margin: 0;
      font-size: 1.2rem;
      color: #fff;
    }

    .table-responsive {
      overflow-x: auto;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
      font-size: 0.875rem;
    }

    .data-table th {
      padding: 0.75rem 1rem;
      border-bottom: 1px solid var(--border-color, #27272a);
      color: var(--text-muted, #94a3b8);
      font-weight: 600;
      text-transform: uppercase;
      font-size: 0.75rem;
    }

    .data-table td {
      padding: 0.85rem 1rem;
      border-bottom: 1px solid rgba(255, 255, 255, 0.05);
      color: #e2e8f0;
    }

    .prop-unit-cell {
      display: flex;
      flex-direction: column;
      gap: 0.2rem;
    }

    .cell-prop { font-weight: 600; }
    .cell-unit { width: fit-content; font-size: 0.75rem; }

    .status-pill {
      display: inline-block;
      padding: 0.2rem 0.6rem;
      border-radius: 12px;
      font-size: 0.75rem;
      font-weight: 600;
    }

    .status-active, .status-completed { background: rgba(52, 211, 153, 0.15); color: #34d399; }
    .status-draft, .status-reported { background: rgba(251, 191, 36, 0.15); color: #fbbf24; }
    .status-inprogress { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .status-terminated, .status-cancelled { background: rgba(248, 113, 113, 0.15); color: #f87171; }

    .priority-badge {
      display: inline-block;
      padding: 0.2rem 0.5rem;
      border-radius: 4px;
      font-size: 0.75rem;
      font-weight: 700;
    }

    .priority-emergency { background: rgba(239, 68, 68, 0.2); color: #ef4444; }
    .priority-high { background: rgba(249, 115, 22, 0.2); color: #f97316; }
    .priority-medium { background: rgba(59, 130, 246, 0.2); color: #3b82f6; }
    .priority-low { background: rgba(148, 163, 184, 0.2); color: #94a3b8; }

    .actions-group {
      display: flex;
      gap: 0.5rem;
    }

    .btn-icon {
      background: rgba(255, 255, 255, 0.05);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 6px;
      padding: 0.35rem 0.5rem;
      cursor: pointer;
    }

    .btn-action-sm {
      border: none;
      padding: 0.3rem 0.65rem;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 600;
      cursor: pointer;
    }

    .btn-action-sm.btn-info { background: #0ea5e9; color: #fff; }
    .btn-action-sm.btn-success { background: #10b981; color: #fff; }

    .btn {
      padding: 0.55rem 1.15rem;
      border-radius: 8px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      border: none;
    }

    .btn-primary { background: #0ea5e9; color: #fff; }
    .btn-secondary { background: rgba(255, 255, 255, 0.08); color: #fff; border: 1px solid #27272a; }
    .btn-success { background: #10b981; color: #fff; }
    .btn-sm { padding: 0.35rem 0.75rem; font-size: 0.8rem; }

    /* MODAL */
    .modal-backdrop {
      position: fixed;
      top: 0; left: 0;
      width: 100vw; height: 100vh;
      background: rgba(0, 0, 0, 0.75);
      backdrop-filter: blur(4px);
      display: flex; align-items: center; justify-content: center;
      z-index: 1000;
    }

    .modal-content {
      background: #18181b;
      border: 1px solid #27272a;
      border-radius: 14px;
      width: 90%;
      max-width: 650px;
      max-height: 90vh;
      overflow-y: auto;
      padding: 1.5rem;
    }

    .modal-sm { max-width: 480px; }
    .modal-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.25rem; }
    .modal-header h2 { margin: 0; font-size: 1.25rem; color: #fff; }
    .btn-close { background: transparent; border: none; color: #94a3b8; font-size: 1.25rem; cursor: pointer; }
    .form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; }
    .full-width { grid-column: 1 / -1; }
    .form-group label { display: block; font-size: 0.8rem; color: #94a3b8; margin-bottom: 0.35rem; }
    .form-control {
      width: 100%;
      background: #09090b;
      border: 1px solid #27272a;
      border-radius: 6px;
      padding: 0.55rem 0.75rem;
      color: #fff;
      font-size: 0.875rem;
      box-sizing: border-box;
    }
    .modal-footer { display: flex; justify-content: flex-end; gap: 0.75rem; margin-top: 1.5rem; }
    .checkbox-row { display: flex; align-items: center; }
    .checkbox-label { display: flex; align-items: center; gap: 0.5rem; cursor: pointer; color: #e2e8f0; }

    .schedule-summary {
      background: rgba(0, 0, 0, 0.25);
      border-radius: 8px;
      padding: 0.75rem 1rem;
      margin-bottom: 1rem;
      display: grid;
      grid-template-columns: 1fr 1fr 1fr;
      font-size: 0.85rem;
      color: #94a3b8;
    }
    .schedule-summary strong { color: #fff; }

    .calc-preview {
      background: rgba(14, 165, 233, 0.1);
      border: 1px dashed rgba(14, 165, 233, 0.3);
      border-radius: 6px;
      padding: 0.5rem 0.75rem;
      margin-top: 1rem;
      font-size: 0.85rem;
      color: #38bdf8;
    }

    .modal-explainer {
      font-size: 0.875rem;
      color: #94a3b8;
      margin-bottom: 1.25rem;
      line-height: 1.4;
    }

    .font-bold { font-weight: 700; }
    .text-accent { color: #38bdf8; }
    .text-success { color: #34d399; }
    .text-danger { color: #f87171; }
    .text-sm { font-size: 0.8rem; color: #94a3b8; }
    .badge { padding: 0.2rem 0.5rem; border-radius: 4px; font-size: 0.75rem; font-weight: 600; }
    .badge-info { background: rgba(14, 165, 233, 0.2); color: #38bdf8; }
    .badge-success { background: rgba(52, 211, 153, 0.2); color: #34d399; }
    .badge-secondary { background: rgba(255, 255, 255, 0.1); color: #94a3b8; }

    .utility-tag { padding: 0.2rem 0.5rem; border-radius: 4px; font-size: 0.75rem; font-weight: 600; }
    .utility-electricity { background: rgba(234, 179, 8, 0.15); color: #eab308; }
    .utility-water { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .utility-gas { background: rgba(249, 115, 22, 0.15); color: #f97316; }
    .utility-hvac { background: rgba(168, 85, 247, 0.15); color: #a855f7; }

    .search-box-sm input {
      background: #09090b;
      border: 1px solid #27272a;
      border-radius: 6px;
      padding: 0.4rem 0.75rem;
      color: #fff;
      font-size: 0.825rem;
    }

    .filter-pills-sm {
      display: flex;
      gap: 0.4rem;
    }

    .filter-pill {
      background: #09090b;
      border: 1px solid #27272a;
      color: #94a3b8;
      padding: 0.25rem 0.65rem;
      border-radius: 15px;
      font-size: 0.75rem;
      cursor: pointer;
    }
    .filter-pill.active {
      background: rgba(14, 165, 233, 0.2);
      border-color: #0ea5e9;
      color: #38bdf8;
    }

    .empty-state { text-align: center; padding: 2.5rem; }
    .empty-icon { font-size: 2.5rem; display: block; margin-bottom: 0.5rem; }
  `]
})
export class LeaseManagementComponent implements OnInit {
  private readonly realEstateService = inject(RealEstateService);
  private readonly toastService = inject(ToastService);

  readonly LeaseStatus = LeaseStatus;
  readonly MaintenancePriority = MaintenancePriority;
  readonly MaintenanceStatus = MaintenanceStatus;
  readonly UtilityType = UtilityType;

  activeTab: 'leases' | 'maintenance' | 'utilities' = 'leases';

  leases = signal<LeaseAgreementDto[]>([]);
  maintenanceTickets = signal<MaintenanceRequestDto[]>([]);
  utilityReadings = signal<UtilityMeterReadingDto[]>([]);
  properties = signal<PropertyDto[]>([]);

  leaseFilterQuery = '';
  maintenanceStatusFilter: MaintenanceStatus | null = null;
  isSubmitting = false;

  lastRentRollResult: RentRollGenerationResultDto | null = null;

  // Rent Roll Modal
  showRentRollModal = false;
  rentRollCutoffDate = new Date().toISOString().substring(0, 10);

  // New Lease Modal
  showNewLeaseModal = false;
  selectedPropertyIdForLease: string | null = null;
  newLeaseStartDate = new Date().toISOString().substring(0, 10);
  newLeaseEndDate = new Date(Date.now() + 365 * 24 * 3600 * 1000).toISOString().substring(0, 10);

  newLease: CreateLeaseRequest = {
    propertyId: '',
    unitId: '',
    tenantPartyId: '00000000-0000-0000-0000-000000000000',
    tenantName: '',
    startDate: '',
    endDate: '',
    monthlyRentAmount: 3000,
    securityDepositAmount: 3000,
    depositReceived: true,
    escalationPercentage: 5,
    billingCycleDay: 1,
    notes: ''
  };

  // Schedule Modal
  showScheduleModal = false;
  activeLeaseForSchedule: LeaseAgreementDto | null = null;

  // Terminate Modal
  showTerminateModal = false;
  leaseToTerminate: LeaseAgreementDto | null = null;
  terminationReason = 'Standard expiration / agreed departure';

  // Maintenance Ticket Modals
  showNewMaintenanceModal = false;
  selectedPropertyIdForTicket: string | null = null;
  newTicket: CreateMaintenanceRequest = {
    propertyId: '',
    unitId: '',
    title: '',
    description: '',
    priority: MaintenancePriority.Medium,
    estimatedCost: 200,
    isBilledToTenant: false
  };

  showCompleteTicketModal = false;
  ticketToComplete: MaintenanceRequestDto | null = null;
  completionActualCost = 0;
  completionResolutionNotes = '';

  // Utility Meter Modal
  showLogMeterModal = false;
  selectedPropertyIdForMeter: string | null = null;
  meterReadingDate = new Date().toISOString().substring(0, 10);
  meterReadingRequest: LogUtilityReadingRequest = {
    propertyId: '',
    unitId: '',
    utilityType: UtilityType.Electricity,
    readingDate: '',
    previousReading: 1000,
    currentReading: 1250,
    ratePerUnit: 0.18
  };

  ngOnInit(): void {
    this.loadProperties();
    this.loadLeases();
    this.loadMaintenance();
    this.loadUtilities();
  }

  switchTab(tab: 'leases' | 'maintenance' | 'utilities'): void {
    this.activeTab = tab;
  }

  refreshCurrentTab(): void {
    if (this.activeTab === 'leases') this.loadLeases();
    else if (this.activeTab === 'maintenance') this.loadMaintenance();
    else if (this.activeTab === 'utilities') this.loadUtilities();
  }

  loadProperties(): void {
    this.realEstateService.getProperties().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.properties.set(res.data);
        }
      }
    });
  }

  loadLeases(): void {
    this.realEstateService.getLeases().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.leases.set(res.data);
        }
      },
      error: () => this.toastService.error('Failed to load leases')
    });
  }

  loadMaintenance(): void {
    this.realEstateService.getMaintenanceRequests().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.maintenanceTickets.set(res.data);
        }
      },
      error: () => this.toastService.error('Failed to load maintenance tickets')
    });
  }

  loadUtilities(): void {
    this.realEstateService.getUtilityReadings().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.utilityReadings.set(res.data);
        }
      },
      error: () => this.toastService.error('Failed to load utility readings')
    });
  }

  filteredLeases(): LeaseAgreementDto[] {
    let result = this.leases();
    if (this.leaseFilterQuery.trim()) {
      const q = this.leaseFilterQuery.toLowerCase();
      result = result.filter(l =>
        l.tenantName.toLowerCase().includes(q) ||
        l.leaseNumber.toLowerCase().includes(q) ||
        l.propertyName.toLowerCase().includes(q) ||
        l.unitNumber.toLowerCase().includes(q)
      );
    }
    return result;
  }

  getActiveLeasesCount(): number {
    return this.leases().filter(l => l.status === LeaseStatus.Active).length;
  }

  getTotalMonthlyRent(): number {
    return this.leases()
      .filter(l => l.status === LeaseStatus.Active)
      .reduce((acc, l) => acc + l.monthlyRentAmount, 0);
  }

  getTotalSecurityDeposits(): number {
    return this.leases()
      .filter(l => l.depositReceived)
      .reduce((acc, l) => acc + l.securityDepositAmount, 0);
  }

  openRentRollModal(): void {
    this.rentRollCutoffDate = new Date().toISOString().substring(0, 10);
    this.showRentRollModal = true;
  }

  executeRentRoll(): void {
    this.isSubmitting = true;
    this.realEstateService.generateRentRoll({
      dueUpToDate: this.rentRollCutoffDate
    }).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        this.showRentRollModal = false;
        if (res.success && res.data) {
          this.lastRentRollResult = res.data;
          this.toastService.success(`Rent roll generated: ${res.data.generatedInvoicesCount} invoices created`);
          this.loadLeases();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to execute rent roll batch');
      }
    });
  }

  openNewLeaseModal(): void {
    this.selectedPropertyIdForLease = null;
    this.newLease = {
      propertyId: '',
      unitId: '',
      tenantPartyId: '11111111-1111-1111-1111-111111111111',
      tenantName: '',
      startDate: this.newLeaseStartDate,
      endDate: this.newLeaseEndDate,
      monthlyRentAmount: 3000,
      securityDepositAmount: 3000,
      depositReceived: true,
      escalationPercentage: 5,
      billingCycleDay: 1,
      notes: ''
    };
    this.showNewLeaseModal = true;
  }

  onPropertySelectedForLease(): void {
    if (this.selectedPropertyIdForLease) {
      this.newLease.propertyId = this.selectedPropertyIdForLease;
      this.newLease.unitId = '';
    }
  }

  availableUnitsForSelectedProperty(): PropertyUnitDto[] {
    if (!this.selectedPropertyIdForLease) return [];
    const prop = this.properties().find(p => p.id === this.selectedPropertyIdForLease);
    if (!prop) return [];
    return prop.units.filter(u => u.status === UnitStatus.Available);
  }

  onUnitSelectedForLease(): void {
    if (!this.selectedPropertyIdForLease || !this.newLease.unitId) return;
    const prop = this.properties().find(p => p.id === this.selectedPropertyIdForLease);
    const unit = prop?.units.find(u => u.id === this.newLease.unitId);
    if (unit) {
      this.newLease.monthlyRentAmount = unit.baseRentAmount;
      this.newLease.securityDepositAmount = unit.baseRentAmount * 2;
    }
  }

  saveNewLease(): void {
    if (!this.newLease.propertyId || !this.newLease.unitId || !this.newLease.tenantName) {
      this.toastService.warning('Please select a property, unit, and tenant name');
      return;
    }

    this.newLease.startDate = this.newLeaseStartDate;
    this.newLease.endDate = this.newLeaseEndDate;

    this.isSubmitting = true;
    this.realEstateService.createLease(this.newLease).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        if (res.success) {
          this.toastService.success('Lease activated successfully');
          this.showNewLeaseModal = false;
          this.loadLeases();
          this.loadProperties();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to create lease');
      }
    });
  }

  openScheduleModal(lease: LeaseAgreementDto): void {
    this.activeLeaseForSchedule = lease;
    this.showScheduleModal = true;
  }

  openTerminateModal(lease: LeaseAgreementDto): void {
    if (confirm(`Terminate lease ${lease.leaseNumber} for ${lease.tenantName}? This will vacate the unit immediately.`)) {
      this.realEstateService.terminateLease(lease.id, {
        terminationDate: new Date().toISOString(),
        reason: 'Terminated early by property manager'
      }).subscribe({
        next: (res) => {
          if (res.success) {
            this.toastService.success('Lease terminated and unit vacated');
            this.loadLeases();
            this.loadProperties();
          }
        },
        error: () => this.toastService.error('Failed to terminate lease')
      });
    }
  }

  // Maintenance methods
  filteredTickets(): MaintenanceRequestDto[] {
    let result = this.maintenanceTickets();
    if (this.maintenanceStatusFilter !== null) {
      result = result.filter(t => t.status === this.maintenanceStatusFilter);
    }
    return result;
  }

  getTicketsCountByStatus(status: MaintenanceStatus): number {
    return this.maintenanceTickets().filter(t => t.status === status).length;
  }

  getEmergencyTicketsCount(): number {
    return this.maintenanceTickets().filter(t => t.priority === MaintenancePriority.Emergency).length;
  }

  openNewMaintenanceModal(): void {
    this.selectedPropertyIdForTicket = null;
    this.newTicket = {
      propertyId: '',
      unitId: '',
      title: '',
      description: '',
      priority: MaintenancePriority.Medium,
      estimatedCost: 250,
      isBilledToTenant: false
    };
    this.showNewMaintenanceModal = true;
  }

  onPropertySelectedForTicket(): void {
    if (this.selectedPropertyIdForTicket) {
      this.newTicket.propertyId = this.selectedPropertyIdForTicket;
      this.newTicket.unitId = '';
    }
  }

  unitsForSelectedTicketProperty(): PropertyUnitDto[] {
    if (!this.selectedPropertyIdForTicket) return [];
    const prop = this.properties().find(p => p.id === this.selectedPropertyIdForTicket);
    return prop?.units || [];
  }

  saveMaintenanceTicket(): void {
    if (!this.newTicket.propertyId || !this.newTicket.unitId || !this.newTicket.title) {
      this.toastService.warning('Please fill in required fields');
      return;
    }

    this.isSubmitting = true;
    this.realEstateService.createMaintenanceRequest(this.newTicket).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        if (res.success) {
          this.toastService.success('Maintenance ticket dispatched');
          this.showNewMaintenanceModal = false;
          this.loadMaintenance();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to create ticket');
      }
    });
  }

  startWorkOrder(ticket: MaintenanceRequestDto): void {
    this.realEstateService.updateMaintenanceStatus(ticket.id, {
      status: MaintenanceStatus.InProgress
    }).subscribe({
      next: (res) => {
        if (res.success) {
          this.toastService.info(`Work order ${ticket.ticketNumber} is now in progress`);
          this.loadMaintenance();
        }
      }
    });
  }

  openCompleteTicketModal(ticket: MaintenanceRequestDto): void {
    this.ticketToComplete = ticket;
    this.completionActualCost = ticket.estimatedCost;
    this.completionResolutionNotes = 'Work finished and inspected';
    this.showCompleteTicketModal = true;
  }

  confirmCompleteTicket(): void {
    if (!this.ticketToComplete) return;

    this.isSubmitting = true;
    this.realEstateService.updateMaintenanceStatus(this.ticketToComplete.id, {
      status: MaintenanceStatus.Completed,
      actualCost: this.completionActualCost,
      resolutionNotes: this.completionResolutionNotes
    }).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        this.showCompleteTicketModal = false;
        if (res.success) {
          this.toastService.success(`Ticket ${this.ticketToComplete?.ticketNumber} marked completed`);
          this.loadMaintenance();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to complete ticket');
      }
    });
  }

  // Utility Metering methods
  openLogMeterModal(): void {
    this.selectedPropertyIdForMeter = null;
    this.meterReadingDate = new Date().toISOString().substring(0, 10);
    this.meterReadingRequest = {
      propertyId: '',
      unitId: '',
      utilityType: UtilityType.Electricity,
      readingDate: this.meterReadingDate,
      previousReading: 12000,
      currentReading: 12650,
      ratePerUnit: 0.20
    };
    this.showLogMeterModal = true;
  }

  onPropertySelectedForMeter(): void {
    if (this.selectedPropertyIdForMeter) {
      this.meterReadingRequest.propertyId = this.selectedPropertyIdForMeter;
      this.meterReadingRequest.unitId = '';
    }
  }

  unitsForSelectedMeterProperty(): PropertyUnitDto[] {
    if (!this.selectedPropertyIdForMeter) return [];
    const prop = this.properties().find(p => p.id === this.selectedPropertyIdForMeter);
    return prop?.units || [];
  }

  saveMeterReading(): void {
    if (!this.meterReadingRequest.propertyId || !this.meterReadingRequest.unitId) {
      this.toastService.warning('Please select a property and unit');
      return;
    }

    this.meterReadingRequest.readingDate = this.meterReadingDate;
    this.isSubmitting = true;
    this.realEstateService.logUtilityReading(this.meterReadingRequest).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        if (res.success) {
          this.toastService.success('Utility reading recorded');
          this.showLogMeterModal = false;
          this.loadUtilities();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to log utility reading');
      }
    });
  }

  // Helpers
  getLeaseStatusName(status: LeaseStatus): string {
    switch (status) {
      case LeaseStatus.Draft: return 'Draft';
      case LeaseStatus.Active: return 'Active';
      case LeaseStatus.Terminated: return 'Terminated';
      case LeaseStatus.Expired: return 'Expired';
      default: return 'Unknown';
    }
  }

  getPriorityName(priority: MaintenancePriority): string {
    switch (priority) {
      case MaintenancePriority.Low: return 'Low';
      case MaintenancePriority.Medium: return 'Medium';
      case MaintenancePriority.High: return 'High';
      case MaintenancePriority.Emergency: return 'Emergency';
      default: return 'Medium';
    }
  }

  getMaintenanceStatusName(status: MaintenanceStatus): string {
    switch (status) {
      case MaintenanceStatus.Reported: return 'Reported';
      case MaintenanceStatus.InProgress: return 'InProgress';
      case MaintenanceStatus.Completed: return 'Completed';
      case MaintenanceStatus.Cancelled: return 'Cancelled';
      default: return 'Unknown';
    }
  }

  getUtilityTypeName(type: UtilityType): string {
    switch (type) {
      case UtilityType.Electricity: return 'Electricity';
      case UtilityType.Water: return 'Water';
      case UtilityType.Gas: return 'Gas';
      case UtilityType.HVAC: return 'HVAC';
      case UtilityType.Internet: return 'Internet';
      default: return 'Utility';
    }
  }
}
