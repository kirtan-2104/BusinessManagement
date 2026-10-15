import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { LogisticsService } from '../../core/services/logistics.service';
import { ToastService } from '../../core/services/toast.service';
import {
  TripDto,
  ConsignmentDto,
  FreightInvoiceDto,
  VehicleDto,
  DriverDto,
  TripStatus,
  StopType,
  StopStatus,
  CreateTripRequest,
  CreateTripStopRequest,
  CreateConsignmentRequest,
  DispatchTripRequest,
  RecordProofOfDeliveryRequest,
  CompleteTripRequest,
  CreateFreightInvoiceRequest
} from '../../core/models/logistics.models';

@Component({
  selector: 'app-trip-dispatch',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="logistics-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🗺️</span>
            <div>
              <h1 class="page-title">Trip Dispatch & Cargo Manifests</h1>
              <p class="page-subtitle">Coordinate route dispatch, multi-drop stops, digital Proof of Delivery (POD), and freight billing</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadAllData()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-outline" (click)="openCreateConsignmentModal()">
            <span class="icon">📦</span> New Consignment
          </button>
          <button class="btn btn-primary" (click)="openCreateTripModal()">
            <span class="icon">➕</span> Plan New Trip
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Trips</span>
          <span class="stat-value">{{ trips().length }}</span>
          <span class="stat-desc">All dispatch manifests</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Active En-Route</span>
          <span class="stat-value">{{ getActiveTripsCount() }}</span>
          <span class="stat-desc">Dispatched & in-transit</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">POD Delivered</span>
          <span class="stat-value">{{ getDeliveredTripsCount() }}</span>
          <span class="stat-desc">Signed & verified</span>
        </div>
        <div class="stat-card stat-primary">
          <span class="stat-label">Completed</span>
          <span class="stat-value">{{ getCompletedTripsCount() }}</span>
          <span class="stat-desc">Finished hauls</span>
        </div>
        <div class="stat-card">
          <span class="stat-label">Total Freight Invoiced</span>
          <span class="stat-value">{{ getTotalFreightInvoiced() | currency }}</span>
          <span class="stat-desc">{{ freightInvoices().length }} invoices generated</span>
        </div>
      </div>

      <!-- MAIN TABS -->
      <div class="tabs-header">
        <button
          class="tab-btn"
          [class.active]="activeTab === 'trips'"
          (click)="activeTab = 'trips'">
          🚚 Trip Manifests ({{ trips().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'consignments'"
          (click)="activeTab = 'consignments'">
          📦 Cargo Consignments ({{ consignments().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'invoices'"
          (click)="activeTab = 'invoices'">
          💵 Freight Billing ({{ freightInvoices().length }})
        </button>
      </div>

      <!-- TAB 1: TRIPS -->
      <section *ngIf="activeTab === 'trips'" class="tab-content">
        <!-- FILTER BAR -->
        <div class="filter-bar">
          <div class="search-box">
            <span class="search-icon">🔍</span>
            <input
              type="text"
              class="input-search"
              placeholder="Search by trip #, vehicle, driver, route..."
              [(ngModel)]="tripSearch" />
          </div>

          <div class="filter-pills">
            <button
              class="filter-pill"
              [class.active]="tripStatusFilter === null"
              (click)="tripStatusFilter = null">
              All
            </button>
            <button
              class="filter-pill"
              [class.active]="tripStatusFilter === TripStatus.Planned"
              (click)="tripStatusFilter = TripStatus.Planned">
              Planned
            </button>
            <button
              class="filter-pill"
              [class.active]="tripStatusFilter === TripStatus.Dispatched"
              (click)="tripStatusFilter = TripStatus.Dispatched">
              Dispatched
            </button>
            <button
              class="filter-pill"
              [class.active]="tripStatusFilter === TripStatus.Delivered"
              (click)="tripStatusFilter = TripStatus.Delivered">
              Delivered
            </button>
            <button
              class="filter-pill"
              [class.active]="tripStatusFilter === TripStatus.Completed"
              (click)="tripStatusFilter = TripStatus.Completed">
              Completed
            </button>
          </div>
        </div>

        <!-- TRIPS TABLE -->
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Trip #</th>
                <th>Route (Origin ➔ Destination)</th>
                <th>Vehicle & Driver</th>
                <th>Cargo Load</th>
                <th>Distance</th>
                <th>Status</th>
                <th>POD Sign-off</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <ng-container *ngFor="let t of filteredTrips()">
                <tr [class.selected-row]="selectedTrip?.id === t.id" (click)="toggleTripDetail(t)">
                  <td>
                    <div class="cell-main">
                      <span class="font-bold text-primary">{{ t.tripNumber }}</span>
                      <span class="sub-text">{{ t.estimatedDepartureDate | date:'shortDate' }}</span>
                    </div>
                  </td>
                  <td>
                    <div class="route-display">
                      <span class="origin">{{ t.originLocation }}</span>
                      <span class="arrow">➔</span>
                      <span class="destination">{{ t.destinationLocation }}</span>
                    </div>
                    <span *ngIf="t.stops.length > 0" class="sub-text">{{ t.stops.length }} drop-off stops</span>
                  </td>
                  <td>
                    <div class="cell-main">
                      <span class="font-bold">{{ t.vehicleNumber }}</span>
                      <span class="sub-text">Driver: {{ t.driverName }}</span>
                    </div>
                  </td>
                  <td>
                    <span class="font-bold">{{ t.totalCargoWeightKg | number:'1.0-0' }} kg</span>
                    <span class="sub-text">{{ t.consignments.length }} shipments</span>
                  </td>
                  <td>
                    <span *ngIf="t.totalDistanceKm > 0" class="font-bold">{{ t.totalDistanceKm | number:'1.0-0' }} km</span>
                    <span *ngIf="t.totalDistanceKm === 0" class="text-muted">—</span>
                  </td>
                  <td>
                    <span class="status-badge" [ngClass]="getTripStatusClass(t.status)">
                      {{ getTripStatusName(t.status) }}
                    </span>
                  </td>
                  <td>
                    <span *ngIf="t.isPodConfirmed" class="status-badge badge-success">
                      ✓ {{ t.podReceiverName }}
                    </span>
                    <span *ngIf="!t.isPodConfirmed" class="status-badge badge-neutral">
                      Pending POD
                    </span>
                  </td>
                  <td class="text-right" (click)="$event.stopPropagation()">
                    <div class="action-buttons">
                      <!-- DISPATCH BUTTON -->
                      <button
                        *ngIf="t.status === TripStatus.Planned"
                        class="btn-sm btn-primary"
                        (click)="openDispatchModal(t)">
                        Dispatch
                      </button>

                      <!-- POD BUTTON -->
                      <button
                        *ngIf="t.status === TripStatus.Dispatched || t.status === TripStatus.InTransit"
                        class="btn-sm btn-outline text-success"
                        (click)="openPodModal(t)">
                        ✍️ Record POD
                      </button>

                      <!-- COMPLETE BUTTON -->
                      <button
                        *ngIf="t.status === TripStatus.Delivered"
                        class="btn-sm btn-success"
                        (click)="openCompleteModal(t)">
                        🏁 Complete
                      </button>

                      <!-- BILLING INVOICE BUTTON -->
                      <button
                        *ngIf="t.status === TripStatus.Delivered || t.status === TripStatus.Completed"
                        class="btn-sm btn-secondary"
                        (click)="openFreightInvoiceModal(t)">
                        💵 Bill Freight
                      </button>
                    </div>
                  </td>
                </tr>

                <!-- EXPANDED DETAIL DRAWER -->
                <tr *ngIf="selectedTrip?.id === t.id" class="detail-drawer-row">
                  <td colspan="8">
                    <div class="detail-drawer">
                      <div class="drawer-header">
                        <h4>Trip Manifest Detail: {{ t.tripNumber }}</h4>
                        <span class="text-muted">Departure: {{ t.estimatedDepartureDate | date:'medium' }}</span>
                      </div>

                      <div class="drawer-grid">
                        <!-- TIMELINE STOPS -->
                        <div class="drawer-card">
                          <h5>Multi-Drop Timeline & Stops</h5>
                          <div class="stops-timeline">
                            <div *ngFor="let s of t.stops" class="timeline-item">
                              <div class="stop-icon" [ngClass]="s.status === StopStatus.Completed ? 'stop-completed' : 'stop-pending'">
                                {{ s.stopSequence }}
                              </div>
                              <div class="stop-info">
                                <span class="font-bold">{{ s.locationName }}</span>
                                <span class="sub-text">{{ s.address }}</span>
                                <div class="stop-meta">
                                  <span class="badge-tag">{{ getStopTypeName(s.stopType) }}</span>
                                  <span class="sub-text">Sched: {{ s.scheduledArrival ? (s.scheduledArrival | date:'shortTime') : 'N/A' }}</span>
                                </div>
                              </div>
                            </div>
                            <div *ngIf="t.stops.length === 0" class="text-muted">No intermediate stops configured.</div>
                          </div>
                        </div>

                        <!-- CARGO CONSIGNMENTS -->
                        <div class="drawer-card">
                          <h5>Cargo Consignments on Manifest</h5>
                          <div class="consignments-list">
                            <div *ngFor="let c of t.consignments" class="consignment-item">
                              <div class="cell-main">
                                <span class="font-bold">{{ c.consignmentNumber }}</span>
                                <span class="sub-text">{{ c.cargoDescription }}</span>
                              </div>
                              <div class="consignment-weight">
                                <span>{{ c.weightKg | number:'1.0-0' }} kg</span>
                                <span class="badge-tag" [class.badge-success]="c.isDelivered">{{ c.isDelivered ? 'Delivered' : 'In-Transit' }}</span>
                              </div>
                            </div>
                            <div *ngIf="t.consignments.length === 0" class="text-muted">No consignments linked to this trip.</div>
                          </div>
                        </div>

                        <!-- POD DETAILS -->
                        <div class="drawer-card" *ngIf="t.isPodConfirmed">
                          <h5>Proof of Delivery Confirmation</h5>
                          <div class="pod-details">
                            <p><strong>Signee Name:</strong> {{ t.podReceiverName }}</p>
                            <p><strong>Contact:</strong> {{ t.podReceiverPhone || '—' }}</p>
                            <p><strong>Delivered At:</strong> {{ t.podDeliveredAt | date:'medium' }}</p>
                            <p><strong>Remarks:</strong> {{ t.podRemarks || 'None' }}</p>
                            <div *ngIf="t.podSignatureUrl" class="signature-preview">
                              <span class="sub-text">Digital Signature Attached:</span>
                              <img [src]="t.podSignatureUrl" alt="POD Signature" class="pod-sig-img" />
                            </div>
                          </div>
                        </div>
                      </div>
                    </div>
                  </td>
                </tr>
              </ng-container>

              <tr *ngIf="filteredTrips().length === 0">
                <td colspan="8" class="empty-state">No trips found matching current criteria.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 2: CONSIGNMENTS -->
      <section *ngIf="activeTab === 'consignments'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Consignment #</th>
                <th>Shipper (Consignor)</th>
                <th>Receiver (Consignee)</th>
                <th>Description</th>
                <th>Weight / Vol</th>
                <th>Declared Value</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let c of consignments()">
                <td class="font-bold text-primary">{{ c.consignmentNumber }}</td>
                <td>
                  <div class="cell-main">
                    <span class="font-bold">{{ c.consignorName }}</span>
                    <span class="sub-text">{{ c.originAddress }}</span>
                  </div>
                </td>
                <td>
                  <div class="cell-main">
                    <span class="font-bold">{{ c.consigneeName }}</span>
                    <span class="sub-text">{{ c.destinationAddress }}</span>
                  </div>
                </td>
                <td>{{ c.cargoDescription }}</td>
                <td>
                  <span class="font-bold">{{ c.weightKg | number:'1.0-0' }} kg</span>
                  <span class="sub-text">{{ c.volumeCbm | number:'1.1-1' }} m³</span>
                </td>
                <td class="font-bold">{{ c.declaredValue | currency }}</td>
                <td>
                  <span class="status-badge" [class.badge-success]="c.isDelivered" [class.badge-info]="!c.isDelivered && c.tripId" [class.badge-neutral]="!c.tripId">
                    {{ c.isDelivered ? 'Delivered' : (c.tripId ? 'In-Transit' : 'Pending') }}
                  </span>
                </td>
              </tr>
              <tr *ngIf="consignments().length === 0">
                <td colspan="7" class="empty-state">No cargo consignments booked.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 3: FREIGHT BILLING -->
      <section *ngIf="activeTab === 'invoices'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Invoice #</th>
                <th>Trip #</th>
                <th>Customer</th>
                <th>Date</th>
                <th>Base Freight</th>
                <th>Fuel Surcharge</th>
                <th>Tolls & Fees</th>
                <th>Total Freight</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let inv of freightInvoices()">
                <td class="font-bold">{{ inv.invoiceNumber }}</td>
                <td>{{ inv.tripNumber }}</td>
                <td class="font-bold">{{ inv.customerName }}</td>
                <td>{{ inv.invoiceDate | date:'mediumDate' }}</td>
                <td>{{ inv.baseFreightRate | currency }}</td>
                <td>{{ inv.fuelSurcharge | currency }}</td>
                <td>{{ (inv.tollCharges + inv.loadingUnloadingCharges + inv.detentionCharges) | currency }}</td>
                <td class="font-bold text-success">{{ inv.totalFreightAmount | currency }}</td>
                <td>
                  <span class="status-badge badge-success">
                    {{ inv.isInvoiced ? 'Linked to AR' : 'Freight Billed' }}
                  </span>
                </td>
              </tr>
              <tr *ngIf="freightInvoices().length === 0">
                <td colspan="9" class="empty-state">No freight invoices generated yet.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- MODAL: PLAN TRIP -->
      <div *ngIf="showCreateTripModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Plan New Trip Manifest</h3>
            <button class="btn-close" (click)="showCreateTripModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Assigned Vehicle *</label>
                <select [(ngModel)]="newTrip.vehicleId" class="form-input">
                  <option *ngFor="let v of vehicles()" [value]="v.id">
                    {{ v.vehicleNumber }} - {{ v.make }} (Cap: {{ v.payloadCapacityKg }} kg)
                  </option>
                </select>
              </div>
              <div class="form-group">
                <label>Assigned Driver *</label>
                <select [(ngModel)]="newTrip.driverId" class="form-input">
                  <option *ngFor="let d of drivers()" [value]="d.id">
                    {{ d.fullName }} ({{ d.driverCode }})
                  </option>
                </select>
              </div>
              <div class="form-group">
                <label>Origin Location *</label>
                <input type="text" [(ngModel)]="newTrip.originLocation" placeholder="e.g. Chicago Hub, IL" class="form-input" />
              </div>
              <div class="form-group">
                <label>Destination Location *</label>
                <input type="text" [(ngModel)]="newTrip.destinationLocation" placeholder="e.g. Columbus Depot, OH" class="form-input" />
              </div>
              <div class="form-group">
                <label>Estimated Departure Date *</label>
                <input type="datetime-local" [(ngModel)]="newTrip.estimatedDepartureDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Estimated Arrival Date *</label>
                <input type="datetime-local" [(ngModel)]="newTrip.estimatedArrivalDate" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Route Notes / Dispatch Instructions</label>
              <textarea [(ngModel)]="newTrip.routeNotes" rows="2" class="form-input" placeholder="Preferred highway routes, rest stops, hazardous cargo handling..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateTripModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveTrip()">Create Trip Manifest</button>
          </div>
        </div>
      </div>

      <!-- MODAL: NEW CONSIGNMENT -->
      <div *ngIf="showCreateConsignmentModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Book Cargo Consignment</h3>
            <button class="btn-close" (click)="showCreateConsignmentModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Consignment # *</label>
                <input type="text" [(ngModel)]="newConsignment.consignmentNumber" placeholder="e.g. CSG-2026-101" class="form-input" />
              </div>
              <div class="form-group">
                <label>Cargo Description *</label>
                <input type="text" [(ngModel)]="newConsignment.cargoDescription" placeholder="e.g. Commercial Electronics" class="form-input" />
              </div>
              <div class="form-group">
                <label>Consignor (Shipper Name) *</label>
                <input type="text" [(ngModel)]="newConsignment.consignorName" placeholder="e.g. Apex Industrial" class="form-input" />
              </div>
              <div class="form-group">
                <label>Origin Address *</label>
                <input type="text" [(ngModel)]="newConsignment.originAddress" placeholder="e.g. 100 Logistics Way, Chicago, IL" class="form-input" />
              </div>
              <div class="form-group">
                <label>Consignee (Receiver Name) *</label>
                <input type="text" [(ngModel)]="newConsignment.consigneeName" placeholder="e.g. Metro SuperStore" class="form-input" />
              </div>
              <div class="form-group">
                <label>Destination Address *</label>
                <input type="text" [(ngModel)]="newConsignment.destinationAddress" placeholder="e.g. 500 Commerce Ave, Minneapolis, MN" class="form-input" />
              </div>
              <div class="form-group">
                <label>Cargo Weight (kg) *</label>
                <input type="number" [(ngModel)]="newConsignment.weightKg" class="form-input" />
              </div>
              <div class="form-group">
                <label>Cargo Volume (m³)</label>
                <input type="number" [(ngModel)]="newConsignment.volumeCbm" class="form-input" />
              </div>
              <div class="form-group">
                <label>Declared Cargo Value ($)</label>
                <input type="number" [(ngModel)]="newConsignment.declaredValue" class="form-input" />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateConsignmentModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveConsignment()">Book Consignment</button>
          </div>
        </div>
      </div>

      <!-- MODAL: DISPATCH TRIP -->
      <div *ngIf="showDispatchModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Dispatch Trip: {{ activeTripAction?.tripNumber }}</h3>
            <button class="btn-close" (click)="showDispatchModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Starting Odometer (km) *</label>
                <input type="number" [(ngModel)]="dispatchReq.startOdometer" class="form-input" />
              </div>
              <div class="form-group">
                <label>Departure Timestamp *</label>
                <input type="datetime-local" [(ngModel)]="dispatchReq.departureTime" class="form-input" />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showDispatchModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="submitDispatch()">Confirm Dispatch</button>
          </div>
        </div>
      </div>

      <!-- MODAL: RECORD POD -->
      <div *ngIf="showPodModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Record Proof of Delivery (POD)</h3>
            <button class="btn-close" (click)="showPodModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Receiver Signee Name *</label>
                <input type="text" [(ngModel)]="podReq.receiverName" placeholder="e.g. Jane Smith (Store Mgr)" class="form-input" />
              </div>
              <div class="form-group">
                <label>Receiver Phone</label>
                <input type="text" [(ngModel)]="podReq.receiverPhone" placeholder="e.g. +1-555-8822" class="form-input" />
              </div>
              <div class="form-group">
                <label>Delivered Timestamp</label>
                <input type="datetime-local" [(ngModel)]="podReq.deliveredAt" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Delivery Remarks / Condition</label>
              <textarea [(ngModel)]="podReq.remarks" rows="2" class="form-input" placeholder="All pallets inspected, zero seal tampering, cargo intact..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showPodModal = false">Cancel</button>
            <button class="btn btn-success" (click)="submitPod()">Sign & Confirm POD</button>
          </div>
        </div>
      </div>

      <!-- MODAL: COMPLETE TRIP -->
      <div *ngIf="showCompleteModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Complete Trip: {{ activeTripAction?.tripNumber }}</h3>
            <button class="btn-close" (click)="showCompleteModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Final Ending Odometer (km) *</label>
                <input type="number" [(ngModel)]="completeReq.endOdometer" class="form-input" />
              </div>
              <div class="form-group">
                <label>Completion Timestamp *</label>
                <input type="datetime-local" [(ngModel)]="completeReq.completionTime" class="form-input" />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCompleteModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="submitComplete()">Complete Trip</button>
          </div>
        </div>
      </div>

      <!-- MODAL: FREIGHT INVOICE -->
      <div *ngIf="showFreightInvoiceModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Generate Freight Billing Invoice</h3>
            <button class="btn-close" (click)="showFreightInvoiceModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Customer Billing Name *</label>
                <input type="text" [(ngModel)]="newInvoice.customerName" placeholder="e.g. Apex Global Supplies" class="form-input" />
              </div>
              <div class="form-group">
                <label>Invoice Date *</label>
                <input type="date" [(ngModel)]="newInvoice.invoiceDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Base Freight Rate ($) *</label>
                <input type="number" [(ngModel)]="newInvoice.baseFreightRate" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Fuel Surcharge ($)</label>
                <input type="number" [(ngModel)]="newInvoice.fuelSurcharge" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Highway Toll Charges ($)</label>
                <input type="number" [(ngModel)]="newInvoice.tollCharges" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Loading / Unloading ($)</label>
                <input type="number" [(ngModel)]="newInvoice.loadingUnloadingCharges" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Detention / Demurrage ($)</label>
                <input type="number" [(ngModel)]="newInvoice.detentionCharges" step="0.01" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Invoice Notes</label>
              <textarea [(ngModel)]="newInvoice.notes" rows="2" class="form-input" placeholder="Payment terms Net 30, bill of lading reference..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showFreightInvoiceModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="submitFreightInvoice()">Issue Freight Invoice</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .logistics-container {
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
      background: rgba(14, 165, 233, 0.1);
      padding: 0.6rem;
      border-radius: 12px;
      border: 1px solid rgba(14, 165, 233, 0.2);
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
    .tab-btn.active { color: #0284c7; border-bottom-color: #0284c7; }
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
    .data-table tr:hover { background: #f8fafc; cursor: pointer; }
    .selected-row { background: #f0f9ff !important; }
    .route-display {
      display: flex;
      align-items: center;
      gap: 0.4rem;
      font-weight: 600;
      font-size: 0.875rem;
    }
    .arrow { color: #0284c7; }
    .cell-main { display: flex; flex-direction: column; gap: 0.2rem; }
    .font-bold { font-weight: 600; }
    .text-primary { color: #0284c7; }
    .sub-text { font-size: 0.75rem; color: #64748b; }
    .status-badge {
      display: inline-block;
      padding: 0.25rem 0.6rem;
      border-radius: 9999px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-planned { background: #f1f5f9; color: #475569; }
    .badge-dispatched { background: #e0f2fe; color: #0369a1; }
    .badge-intransit { background: #e0e7ff; color: #4338ca; }
    .badge-delivered, .badge-success { background: #dcfce7; color: #15803d; }
    .badge-completed { background: #ccfbf1; color: #0f766e; }
    .badge-cancelled { background: #fee2e2; color: #b91c1c; }
    .badge-neutral { background: #f1f5f9; color: #64748b; }
    .badge-tag {
      font-size: 0.7rem;
      background: #f1f5f9;
      padding: 0.15rem 0.4rem;
      border-radius: 4px;
      color: #334155;
      width: fit-content;
      font-weight: 500;
    }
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
    .btn-primary { background: #0284c7; color: #ffffff; }
    .btn-primary:hover { background: #0369a1; }
    .btn-secondary { background: #f1f5f9; color: #0f172a; border: 1px solid #cbd5e1; }
    .btn-secondary:hover { background: #e2e8f0; }
    .btn-outline { background: #ffffff; border: 1px solid #cbd5e1; color: #334155; }
    .btn-outline:hover { background: #f8fafc; }
    .btn-success { background: #16a34a; color: #ffffff; }
    .btn-success:hover { background: #15803d; }
    .btn-sm { padding: 0.3rem 0.6rem; font-size: 0.75rem; }
    .text-right { text-align: right; }
    .text-success { color: #16a34a; }
    .text-muted { color: #94a3b8; }

    /* Drawer detail */
    .detail-drawer-row { background: #f8fafc; }
    .detail-drawer {
      padding: 1.25rem;
      border-radius: 8px;
      background: #ffffff;
      border: 1px solid #e2e8f0;
      margin: 0.5rem 0;
    }
    .drawer-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1rem;
      border-bottom: 1px solid #e2e8f0;
      padding-bottom: 0.5rem;
    }
    .drawer-header h4 { margin: 0; color: #0f172a; }
    .drawer-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
      gap: 1rem;
    }
    .drawer-card {
      background: #f8fafc;
      padding: 1rem;
      border-radius: 8px;
      border: 1px solid #e2e8f0;
    }
    .drawer-card h5 { margin: 0 0 0.75rem 0; font-size: 0.85rem; color: #475569; text-transform: uppercase; }
    .stops-timeline { display: flex; flex-direction: column; gap: 0.75rem; }
    .timeline-item { display: flex; gap: 0.6rem; align-items: flex-start; }
    .stop-icon {
      width: 24px;
      height: 24px;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.75rem;
      font-weight: 700;
    }
    .stop-completed { background: #dcfce7; color: #15803d; }
    .stop-pending { background: #e2e8f0; color: #64748b; }
    .stop-info { display: flex; flex-direction: column; gap: 0.15rem; }
    .stop-meta { display: flex; gap: 0.5rem; align-items: center; margin-top: 0.2rem; }
    .consignments-list { display: flex; flex-direction: column; gap: 0.5rem; }
    .consignment-item {
      display: flex;
      justify-content: space-between;
      padding: 0.4rem;
      background: #ffffff;
      border-radius: 6px;
      border: 1px solid #e2e8f0;
    }
    .consignment-weight { display: flex; flex-direction: column; align-items: flex-end; gap: 0.2rem; }
    .pod-details p { margin: 0.3rem 0; font-size: 0.85rem; }
    .pod-sig-img { max-height: 40px; margin-top: 0.4rem; border: 1px dashed #cbd5e1; border-radius: 4px; }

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
export class TripDispatchComponent implements OnInit {
  private readonly logisticsService = inject(LogisticsService);
  private readonly toastService = inject(ToastService);

  readonly TripStatus = TripStatus;
  readonly StopType = StopType;
  readonly StopStatus = StopStatus;

  activeTab: 'trips' | 'consignments' | 'invoices' = 'trips';

  // Signals
  trips = signal<TripDto[]>([]);
  consignments = signal<ConsignmentDto[]>([]);
  freightInvoices = signal<FreightInvoiceDto[]>([]);
  vehicles = signal<VehicleDto[]>([]);
  drivers = signal<DriverDto[]>([]);

  // Search & Filter
  tripSearch = '';
  tripStatusFilter: TripStatus | null = null;
  selectedTrip: TripDto | null = null;

  // Modals state
  showCreateTripModal = false;
  showCreateConsignmentModal = false;
  showDispatchModal = false;
  showPodModal = false;
  showCompleteModal = false;
  showFreightInvoiceModal = false;

  activeTripAction: TripDto | null = null;

  // Forms
  newTrip: CreateTripRequest = {
    vehicleId: '',
    driverId: '',
    originLocation: '',
    destinationLocation: '',
    estimatedDepartureDate: new Date().toISOString().substring(0, 16),
    estimatedArrivalDate: new Date(Date.now() + 8 * 3600000).toISOString().substring(0, 16)
  };

  newConsignment: CreateConsignmentRequest = {
    consignmentNumber: '',
    consignorPartyId: '00000000-0000-0000-0000-000000000001',
    consignorName: '',
    originAddress: '',
    consigneePartyId: '00000000-0000-0000-0000-000000000002',
    consigneeName: '',
    destinationAddress: '',
    cargoDescription: '',
    weightKg: 2500,
    volumeCbm: 10,
    declaredValue: 25000
  };

  dispatchReq: DispatchTripRequest = {
    startOdometer: 0,
    departureTime: new Date().toISOString()
  };

  podReq: RecordProofOfDeliveryRequest = {
    receiverName: '',
    receiverPhone: '',
    deliveredAt: new Date().toISOString(),
    signatureUrl: 'data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciPjwvc3ZnPg==',
    remarks: ''
  };

  completeReq: CompleteTripRequest = {
    endOdometer: 0,
    completionTime: new Date().toISOString()
  };

  newInvoice: CreateFreightInvoiceRequest = {
    tripId: '',
    customerPartyId: '00000000-0000-0000-0000-000000000002',
    customerName: '',
    invoiceDate: new Date().toISOString().substring(0, 10),
    baseFreightRate: 1500,
    fuelSurcharge: 180,
    tollCharges: 35,
    loadingUnloadingCharges: 50,
    detentionCharges: 0
  };

  ngOnInit(): void {
    this.loadAllData();
  }

  loadAllData(): void {
    this.loadTrips();
    this.loadConsignments();
    this.loadFreightInvoices();
    this.loadVehicles();
    this.loadDrivers();
  }

  loadTrips(): void {
    this.logisticsService.getTrips().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.trips.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load trips.')
    });
  }

  loadConsignments(): void {
    this.logisticsService.getConsignments().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.consignments.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load consignments.')
    });
  }

  loadFreightInvoices(): void {
    this.logisticsService.getFreightInvoices().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.freightInvoices.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load freight invoices.')
    });
  }

  loadVehicles(): void {
    this.logisticsService.getVehicles().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.vehicles.set(res.data);
        }
      }
    });
  }

  loadDrivers(): void {
    this.logisticsService.getDrivers().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.drivers.set(res.data);
        }
      }
    });
  }

  toggleTripDetail(trip: TripDto): void {
    if (this.selectedTrip?.id === trip.id) {
      this.selectedTrip = null;
    } else {
      this.selectedTrip = trip;
    }
  }

  filteredTrips(): TripDto[] {
    return this.trips().filter(t => {
      const matchSearch =
        !this.tripSearch ||
        t.tripNumber.toLowerCase().includes(this.tripSearch.toLowerCase()) ||
        t.vehicleNumber.toLowerCase().includes(this.tripSearch.toLowerCase()) ||
        t.driverName.toLowerCase().includes(this.tripSearch.toLowerCase()) ||
        t.originLocation.toLowerCase().includes(this.tripSearch.toLowerCase()) ||
        t.destinationLocation.toLowerCase().includes(this.tripSearch.toLowerCase());

      const matchStatus = this.tripStatusFilter === null || t.status === this.tripStatusFilter;

      return matchSearch && matchStatus;
    });
  }

  // Metrics
  getActiveTripsCount(): number {
    return this.trips().filter(t => t.status === TripStatus.Dispatched || t.status === TripStatus.InTransit).length;
  }

  getDeliveredTripsCount(): number {
    return this.trips().filter(t => t.status === TripStatus.Delivered).length;
  }

  getCompletedTripsCount(): number {
    return this.trips().filter(t => t.status === TripStatus.Completed).length;
  }

  getTotalFreightInvoiced(): number {
    return this.freightInvoices().reduce((acc, curr) => acc + curr.totalFreightAmount, 0);
  }

  // Modal Openers
  openCreateTripModal(): void {
    const vId = this.vehicles()[0]?.id || '';
    const dId = this.drivers()[0]?.id || '';
    this.newTrip = {
      vehicleId: vId,
      driverId: dId,
      originLocation: '',
      destinationLocation: '',
      estimatedDepartureDate: new Date().toISOString().substring(0, 16),
      estimatedArrivalDate: new Date(Date.now() + 8 * 3600000).toISOString().substring(0, 16)
    };
    this.showCreateTripModal = true;
  }

  openCreateConsignmentModal(): void {
    this.newConsignment = {
      consignmentNumber: 'CSG-' + new Date().getFullYear() + '-' + Math.floor(1000 + Math.random() * 9000),
      consignorPartyId: '00000000-0000-0000-0000-000000000001',
      consignorName: '',
      originAddress: '',
      consigneePartyId: '00000000-0000-0000-0000-000000000002',
      consigneeName: '',
      destinationAddress: '',
      cargoDescription: '',
      weightKg: 2500,
      volumeCbm: 10,
      declaredValue: 25000
    };
    this.showCreateConsignmentModal = true;
  }

  openDispatchModal(trip: TripDto): void {
    this.activeTripAction = trip;
    this.dispatchReq = {
      startOdometer: trip.startOdometerKm || 10000,
      departureTime: new Date().toISOString()
    };
    this.showDispatchModal = true;
  }

  openPodModal(trip: TripDto): void {
    this.activeTripAction = trip;
    this.podReq = {
      receiverName: '',
      receiverPhone: '',
      deliveredAt: new Date().toISOString(),
      signatureUrl: 'data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciPjwvc3ZnPg==',
      remarks: 'Cargo received in good order'
    };
    this.showPodModal = true;
  }

  openCompleteModal(trip: TripDto): void {
    this.activeTripAction = trip;
    this.completeReq = {
      endOdometer: (trip.startOdometerKm || 10000) + 450,
      completionTime: new Date().toISOString()
    };
    this.showCompleteModal = true;
  }

  openFreightInvoiceModal(trip: TripDto): void {
    this.activeTripAction = trip;
    this.newInvoice = {
      tripId: trip.id,
      customerPartyId: '00000000-0000-0000-0000-000000000002',
      customerName: trip.consignments[0]?.consigneeName || 'Consignee Client',
      invoiceDate: new Date().toISOString().substring(0, 10),
      baseFreightRate: 1500,
      fuelSurcharge: 180,
      tollCharges: 35,
      loadingUnloadingCharges: 50,
      detentionCharges: 0
    };
    this.showFreightInvoiceModal = true;
  }

  // Submissions
  saveTrip(): void {
    if (!this.newTrip.vehicleId || !this.newTrip.driverId || !this.newTrip.originLocation || !this.newTrip.destinationLocation) {
      this.toastService.warning('Vehicle, driver, origin, and destination are required.');
      return;
    }
    this.logisticsService.createTrip(this.newTrip).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Trip manifest created successfully.');
          this.showCreateTripModal = false;
          this.loadTrips();
        }
      },
      error: err => this.toastService.error('Failed to create trip manifest.')
    });
  }

  saveConsignment(): void {
    if (!this.newConsignment.consignmentNumber || !this.newConsignment.consignorName || !this.newConsignment.consigneeName) {
      this.toastService.warning('Consignment number, consignor, and consignee are required.');
      return;
    }
    this.logisticsService.createConsignment(this.newConsignment).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Consignment booked successfully.');
          this.showCreateConsignmentModal = false;
          this.loadConsignments();
        }
      },
      error: err => this.toastService.error('Failed to book consignment.')
    });
  }

  submitDispatch(): void {
    if (!this.activeTripAction) return;
    this.logisticsService.dispatchTrip(this.activeTripAction.id, this.dispatchReq).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Trip dispatched successfully.');
          this.showDispatchModal = false;
          this.loadTrips();
          this.loadVehicles();
          this.loadDrivers();
        }
      },
      error: err => this.toastService.error('Failed to dispatch trip.')
    });
  }

  submitPod(): void {
    if (!this.activeTripAction || !this.podReq.receiverName) {
      this.toastService.warning('Receiver signee name is required.');
      return;
    }
    this.logisticsService.recordPod(this.activeTripAction.id, this.podReq).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Proof of Delivery (POD) confirmed.');
          this.showPodModal = false;
          this.loadTrips();
          this.loadConsignments();
        }
      },
      error: err => this.toastService.error('Failed to record POD.')
    });
  }

  submitComplete(): void {
    if (!this.activeTripAction) return;
    this.logisticsService.completeTrip(this.activeTripAction.id, this.completeReq).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Trip marked completed.');
          this.showCompleteModal = false;
          this.loadTrips();
          this.loadVehicles();
          this.loadDrivers();
        }
      },
      error: err => this.toastService.error('Failed to complete trip.')
    });
  }

  submitFreightInvoice(): void {
    if (!this.activeTripAction || !this.newInvoice.customerName || !this.newInvoice.baseFreightRate) {
      this.toastService.warning('Customer name and base freight rate are required.');
      return;
    }
    this.logisticsService.createFreightInvoice(this.newInvoice).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Freight invoice generated.');
          this.showFreightInvoiceModal = false;
          this.loadFreightInvoices();
        }
      },
      error: err => this.toastService.error('Failed to create freight invoice.')
    });
  }

  // Display Helpers
  getTripStatusName(status: TripStatus): string {
    switch (status) {
      case TripStatus.Planned: return 'Planned';
      case TripStatus.Dispatched: return 'Dispatched';
      case TripStatus.InTransit: return 'In-Transit';
      case TripStatus.Arrived: return 'Arrived';
      case TripStatus.Delivered: return 'Delivered';
      case TripStatus.Completed: return 'Completed';
      case TripStatus.Cancelled: return 'Cancelled';
      default: return 'Unknown';
    }
  }

  getTripStatusClass(status: TripStatus): string {
    switch (status) {
      case TripStatus.Planned: return 'badge-planned';
      case TripStatus.Dispatched: return 'badge-dispatched';
      case TripStatus.InTransit: return 'badge-intransit';
      case TripStatus.Arrived: return 'badge-info';
      case TripStatus.Delivered: return 'badge-delivered';
      case TripStatus.Completed: return 'badge-completed';
      case TripStatus.Cancelled: return 'badge-cancelled';
      default: return '';
    }
  }

  getStopTypeName(type: StopType): string {
    switch (type) {
      case StopType.Pickup: return 'Pickup';
      case StopType.Delivery: return 'Delivery';
      case StopType.Waypoint: return 'Waypoint';
      default: return 'Stop';
    }
  }
}
