import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { LogisticsService } from '../../core/services/logistics.service';
import { ToastService } from '../../core/services/toast.service';
import {
  VehicleDto,
  DriverDto,
  FuelLogDto,
  FleetMaintenanceRecordDto,
  VehicleType,
  VehicleStatus,
  DriverStatus,
  LicenseType,
  FuelType,
  CreateVehicleRequest,
  CreateDriverRequest,
  LogFuelRequest,
  LogFleetMaintenanceRequest
} from '../../core/models/logistics.models';

@Component({
  selector: 'app-fleet-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="logistics-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🚛</span>
            <div>
              <h1 class="page-title">Fleet & Drivers Management</h1>
              <p class="page-subtitle">Track vehicles, driver rosters, odometer telemetry, fuel logs, and fleet maintenance</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadAllData()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-outline" (click)="openLogFuelModal()">
            <span class="icon">⛽</span> Log Fuel
          </button>
          <button class="btn btn-outline" (click)="openLogMaintenanceModal()">
            <span class="icon">🔧</span> Log Service
          </button>
          <button class="btn btn-secondary" (click)="openCreateDriverModal()">
            <span class="icon">👤</span> Add Driver
          </button>
          <button class="btn btn-primary" (click)="openCreateVehicleModal()">
            <span class="icon">➕</span> Add Vehicle
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Vehicles</span>
          <span class="stat-value">{{ vehicles().length }}</span>
          <span class="stat-desc">Active fleet units</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Available Vehicles</span>
          <span class="stat-value">{{ getAvailableVehiclesCount() }}</span>
          <span class="stat-desc">Ready for dispatch</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">On Trip</span>
          <span class="stat-value">{{ getDispatchedVehiclesCount() }}</span>
          <span class="stat-desc">Currently in-transit</span>
        </div>
        <div class="stat-card stat-warning">
          <span class="stat-label">In Maintenance</span>
          <span class="stat-value">{{ getMaintenanceVehiclesCount() }}</span>
          <span class="stat-desc">Servicing & repairs</span>
        </div>
        <div class="stat-card stat-primary">
          <span class="stat-label">Drivers Roster</span>
          <span class="stat-value">{{ drivers().length }}</span>
          <span class="stat-desc">{{ getAvailableDriversCount() }} available</span>
        </div>
        <div class="stat-card">
          <span class="stat-label">Total Fuel Logged</span>
          <span class="stat-value">{{ getTotalFuelCost() | currency }}</span>
          <span class="stat-desc">{{ fuelLogs().length }} fill-up logs</span>
        </div>
      </div>

      <!-- MAIN TABS -->
      <div class="tabs-header">
        <button
          class="tab-btn"
          [class.active]="activeTab === 'vehicles'"
          (click)="activeTab = 'vehicles'">
          🚚 Vehicles & Telemetry ({{ vehicles().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'drivers'"
          (click)="activeTab = 'drivers'">
          👨‍✈️ Driver Roster ({{ drivers().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'fuel'"
          (click)="activeTab = 'fuel'">
          ⛽ Fuel & Mileage ({{ fuelLogs().length }})
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab === 'maintenance'"
          (click)="activeTab = 'maintenance'">
          🛠️ Maintenance History ({{ maintenanceRecords().length }})
        </button>
      </div>

      <!-- TAB 1: VEHICLES -->
      <section *ngIf="activeTab === 'vehicles'" class="tab-content">
        <!-- FILTER BAR -->
        <div class="filter-bar">
          <div class="search-box">
            <span class="search-icon">🔍</span>
            <input
              type="text"
              class="input-search"
              placeholder="Search by vehicle #, plate, make, model..."
              [(ngModel)]="vehicleSearch" />
          </div>

          <div class="filter-pills">
            <button
              class="filter-pill"
              [class.active]="vehicleStatusFilter === null"
              (click)="vehicleStatusFilter = null">
              All Statuses
            </button>
            <button
              class="filter-pill"
              [class.active]="vehicleStatusFilter === VehicleStatus.Available"
              (click)="vehicleStatusFilter = VehicleStatus.Available">
              Available
            </button>
            <button
              class="filter-pill"
              [class.active]="vehicleStatusFilter === VehicleStatus.Dispatched"
              (click)="vehicleStatusFilter = VehicleStatus.Dispatched">
              Dispatched
            </button>
            <button
              class="filter-pill"
              [class.active]="vehicleStatusFilter === VehicleStatus.InMaintenance"
              (click)="vehicleStatusFilter = VehicleStatus.InMaintenance">
              Maintenance
            </button>
          </div>
        </div>

        <!-- VEHICLES TABLE -->
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Vehicle / Plate</th>
                <th>Type</th>
                <th>Make & Model</th>
                <th>Capacity (Payload / Vol)</th>
                <th>Odometer</th>
                <th>Fuel Type</th>
                <th>Status</th>
                <th>Compliance</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let v of filteredVehicles()">
                <td>
                  <div class="cell-main">
                    <span class="font-bold">{{ v.vehicleNumber }}</span>
                    <span class="badge-tag">{{ v.plateNumber }}</span>
                  </div>
                </td>
                <td>{{ getVehicleTypeName(v.vehicleType) }}</td>
                <td>{{ v.make }} {{ v.model }} ({{ v.year }})</td>
                <td>
                  <span class="metric-line">{{ v.payloadCapacityKg | number:'1.0-0' }} kg</span>
                  <span class="sub-text">{{ v.volumeCapacityCbm | number:'1.1-1' }} m³</span>
                </td>
                <td>{{ v.currentOdometerKm | number:'1.0-0' }} km</td>
                <td>{{ getFuelTypeName(v.fuelType) }}</td>
                <td>
                  <span class="status-badge" [ngClass]="getVehicleStatusClass(v.status)">
                    {{ getVehicleStatusName(v.status) }}
                  </span>
                </td>
                <td>
                  <div class="compliance-tags">
                    <span
                      class="mini-badge"
                      [class.badge-ok]="isDateValid(v.insuranceExpiryDate)"
                      [class.badge-warn]="!isDateValid(v.insuranceExpiryDate)">
                      Ins: {{ v.insuranceExpiryDate ? (v.insuranceExpiryDate | date:'shortDate') : 'N/A' }}
                    </span>
                    <span
                      class="mini-badge"
                      [class.badge-ok]="isDateValid(v.fitnessCertificateExpiryDate)"
                      [class.badge-warn]="!isDateValid(v.fitnessCertificateExpiryDate)">
                      Fit: {{ v.fitnessCertificateExpiryDate ? (v.fitnessCertificateExpiryDate | date:'shortDate') : 'N/A' }}
                    </span>
                  </div>
                </td>
                <td class="text-right">
                  <div class="action-buttons">
                    <button
                      *ngIf="v.status === VehicleStatus.Available"
                      class="btn-icon"
                      title="Send to Maintenance"
                      (click)="setVehicleStatus(v.id, VehicleStatus.InMaintenance)">
                      🔧
                    </button>
                    <button
                      *ngIf="v.status === VehicleStatus.InMaintenance"
                      class="btn-icon text-success"
                      title="Release from Maintenance"
                      (click)="setVehicleStatus(v.id, VehicleStatus.Available)">
                      ✅
                    </button>
                  </div>
                </td>
              </tr>
              <tr *ngIf="filteredVehicles().length === 0">
                <td colspan="9" class="empty-state">
                  No vehicles found matching current criteria.
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 2: DRIVERS -->
      <section *ngIf="activeTab === 'drivers'" class="tab-content">
        <!-- DRIVERS TABLE -->
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Driver Code & Name</th>
                <th>Contact</th>
                <th>License Details</th>
                <th>Expiry</th>
                <th>Status</th>
                <th>Active Assignment</th>
                <th class="text-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let d of drivers()">
                <td>
                  <div class="cell-main">
                    <span class="font-bold">{{ d.fullName }}</span>
                    <span class="sub-text">Code: {{ d.driverCode }}</span>
                  </div>
                </td>
                <td>{{ d.contactPhone }}</td>
                <td>
                  <span class="font-mono">{{ d.licenseNumber }}</span>
                  <span class="sub-text">{{ getLicenseTypeName(d.licenseType) }}</span>
                </td>
                <td>
                  <span
                    class="status-badge"
                    [class.badge-success]="isDateValid(d.licenseExpiryDate)"
                    [class.badge-danger]="!isDateValid(d.licenseExpiryDate)">
                    {{ d.licenseExpiryDate | date:'mediumDate' }}
                  </span>
                </td>
                <td>
                  <span class="status-badge" [ngClass]="getDriverStatusClass(d.status)">
                    {{ getDriverStatusName(d.status) }}
                  </span>
                </td>
                <td>
                  <span *ngIf="d.currentTripId" class="badge-tag">Trip #{{ d.currentTripId | slice:0:8 }}</span>
                  <span *ngIf="!d.currentTripId" class="text-muted">Unassigned</span>
                </td>
                <td class="text-right">
                  <div class="action-buttons">
                    <button
                      *ngIf="d.status === DriverStatus.Available"
                      class="btn-sm btn-outline"
                      (click)="setDriverStatus(d.id, DriverStatus.OnLeave)">
                      Set Leave
                    </button>
                    <button
                      *ngIf="d.status === DriverStatus.OnLeave || d.status === DriverStatus.Suspended"
                      class="btn-sm btn-primary"
                      (click)="setDriverStatus(d.id, DriverStatus.Available)">
                      Set Available
                    </button>
                  </div>
                </td>
              </tr>
              <tr *ngIf="drivers().length === 0">
                <td colspan="7" class="empty-state">No drivers registered in the fleet roster.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 3: FUEL LOGS -->
      <section *ngIf="activeTab === 'fuel'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Date</th>
                <th>Vehicle #</th>
                <th>Driver</th>
                <th>Station</th>
                <th>Odometer</th>
                <th>Quantity</th>
                <th>Rate / L</th>
                <th>Total Cost</th>
                <th>Receipt #</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let f of fuelLogs()">
                <td>{{ f.logDate | date:'mediumDate' }}</td>
                <td class="font-bold">{{ f.vehicleNumber }}</td>
                <td>{{ f.driverName }}</td>
                <td>{{ f.fuelStationName }}</td>
                <td>{{ f.odometerKm | number:'1.0-0' }} km</td>
                <td>{{ f.fuelQuantityLiters | number:'1.1-1' }} L</td>
                <td>{{ f.ratePerLiter | currency }}</td>
                <td class="font-bold text-success">{{ f.totalCost | currency }}</td>
                <td>{{ f.receiptNumber || '—' }}</td>
              </tr>
              <tr *ngIf="fuelLogs().length === 0">
                <td colspan="9" class="empty-state">No fuel consumption logs recorded yet.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- TAB 4: MAINTENANCE -->
      <section *ngIf="activeTab === 'maintenance'" class="tab-content">
        <div class="table-container">
          <table class="data-table">
            <thead>
              <tr>
                <th>Date</th>
                <th>Vehicle #</th>
                <th>Service Type</th>
                <th>Odometer</th>
                <th>Service Provider</th>
                <th>Cost</th>
                <th>Invoice #</th>
                <th>Description</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let m of maintenanceRecords()">
                <td>{{ m.maintenanceDate | date:'mediumDate' }}</td>
                <td class="font-bold">{{ m.vehicleNumber }}</td>
                <td>{{ m.serviceType }}</td>
                <td>{{ m.odometerKm | number:'1.0-0' }} km</td>
                <td>{{ m.serviceProviderName }}</td>
                <td class="font-bold text-warning">{{ m.cost | currency }}</td>
                <td>{{ m.invoiceNumber || '—' }}</td>
                <td>{{ m.description || '—' }}</td>
              </tr>
              <tr *ngIf="maintenanceRecords().length === 0">
                <td colspan="8" class="empty-state">No vehicle maintenance logs recorded yet.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- MODAL: ADD VEHICLE -->
      <div *ngIf="showCreateVehicleModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Add New Fleet Vehicle</h3>
            <button class="btn-close" (click)="showCreateVehicleModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Vehicle Identifier / Code *</label>
                <input type="text" [(ngModel)]="newVehicle.vehicleNumber" placeholder="e.g. TRK-201" class="form-input" />
              </div>
              <div class="form-group">
                <label>License Plate Number *</label>
                <input type="text" [(ngModel)]="newVehicle.plateNumber" placeholder="e.g. IL-492-TRK" class="form-input" />
              </div>
              <div class="form-group">
                <label>Vehicle Type</label>
                <select [(ngModel)]="newVehicle.vehicleType" class="form-input">
                  <option [ngValue]="VehicleType.Truck">Truck</option>
                  <option [ngValue]="VehicleType.Trailer">Trailer</option>
                  <option [ngValue]="VehicleType.Van">Cargo Van</option>
                  <option [ngValue]="VehicleType.ContainerCarrier">Container Carrier</option>
                  <option [ngValue]="VehicleType.Tanker">Tanker</option>
                  <option [ngValue]="VehicleType.Flatbed">Flatbed</option>
                </select>
              </div>
              <div class="form-group">
                <label>Fuel Type</label>
                <select [(ngModel)]="newVehicle.fuelType" class="form-input">
                  <option [ngValue]="FuelType.Diesel">Diesel</option>
                  <option [ngValue]="FuelType.Electric">Electric</option>
                  <option [ngValue]="FuelType.CNG">CNG</option>
                  <option [ngValue]="FuelType.Petrol">Petrol</option>
                </select>
              </div>
              <div class="form-group">
                <label>Make</label>
                <input type="text" [(ngModel)]="newVehicle.make" placeholder="e.g. Kenworth" class="form-input" />
              </div>
              <div class="form-group">
                <label>Model</label>
                <input type="text" [(ngModel)]="newVehicle.model" placeholder="e.g. T680" class="form-input" />
              </div>
              <div class="form-group">
                <label>Year</label>
                <input type="number" [(ngModel)]="newVehicle.year" class="form-input" />
              </div>
              <div class="form-group">
                <label>Current Odometer (km)</label>
                <input type="number" [(ngModel)]="newVehicle.currentOdometerKm" class="form-input" />
              </div>
              <div class="form-group">
                <label>Payload Capacity (kg)</label>
                <input type="number" [(ngModel)]="newVehicle.payloadCapacityKg" class="form-input" />
              </div>
              <div class="form-group">
                <label>Volume Capacity (m³)</label>
                <input type="number" [(ngModel)]="newVehicle.volumeCapacityCbm" class="form-input" />
              </div>
              <div class="form-group">
                <label>Insurance Expiry Date</label>
                <input type="date" [(ngModel)]="newVehicle.insuranceExpiryDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Fitness Certificate Expiry</label>
                <input type="date" [(ngModel)]="newVehicle.fitnessCertificateExpiryDate" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Notes / Remarks</label>
              <textarea [(ngModel)]="newVehicle.notes" rows="2" class="form-input" placeholder="Telematics unit ID, special certifications..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateVehicleModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveVehicle()">Save Vehicle</button>
          </div>
        </div>
      </div>

      <!-- MODAL: ADD DRIVER -->
      <div *ngIf="showCreateDriverModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Add New Commercial Driver</h3>
            <button class="btn-close" (click)="showCreateDriverModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Driver Code *</label>
                <input type="text" [(ngModel)]="newDriver.driverCode" placeholder="e.g. DRV-102" class="form-input" />
              </div>
              <div class="form-group">
                <label>Full Name *</label>
                <input type="text" [(ngModel)]="newDriver.fullName" placeholder="e.g. Marcus Vance" class="form-input" />
              </div>
              <div class="form-group">
                <label>Contact Phone *</label>
                <input type="text" [(ngModel)]="newDriver.contactPhone" placeholder="e.g. +1-555-0199" class="form-input" />
              </div>
              <div class="form-group">
                <label>License Number *</label>
                <input type="text" [(ngModel)]="newDriver.licenseNumber" placeholder="e.g. CDL-IL-98112" class="form-input" />
              </div>
              <div class="form-group">
                <label>License Type</label>
                <select [(ngModel)]="newDriver.licenseType" class="form-input">
                  <option [ngValue]="LicenseType.HeavyCommercial">Heavy Commercial (CDL-A)</option>
                  <option [ngValue]="LicenseType.MediumCommercial">Medium Commercial (CDL-B)</option>
                  <option [ngValue]="LicenseType.LightCommercial">Light Commercial (CDL-C)</option>
                </select>
              </div>
              <div class="form-group">
                <label>License Expiry Date *</label>
                <input type="date" [(ngModel)]="newDriver.licenseExpiryDate" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Certifications & Notes</label>
              <textarea [(ngModel)]="newDriver.notes" rows="2" class="form-input" placeholder="Hazmat, Tanker, Doubles endorsements..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateDriverModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveDriver()">Save Driver</button>
          </div>
        </div>
      </div>

      <!-- MODAL: LOG FUEL -->
      <div *ngIf="showLogFuelModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Log Fuel Fill-Up</h3>
            <button class="btn-close" (click)="showLogFuelModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Vehicle *</label>
                <select [(ngModel)]="newFuel.vehicleId" class="form-input">
                  <option *ngFor="let v of vehicles()" [value]="v.id">{{ v.vehicleNumber }} ({{ v.plateNumber }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Driver *</label>
                <select [(ngModel)]="newFuel.driverId" class="form-input">
                  <option *ngFor="let d of drivers()" [value]="d.id">{{ d.fullName }} ({{ d.driverCode }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Date *</label>
                <input type="date" [(ngModel)]="newFuel.logDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Fuel Station Name *</label>
                <input type="text" [(ngModel)]="newFuel.fuelStationName" placeholder="e.g. Love's Travel Stop #52" class="form-input" />
              </div>
              <div class="form-group">
                <label>Fuel Quantity (Liters) *</label>
                <input type="number" [(ngModel)]="newFuel.fuelQuantityLiters" class="form-input" />
              </div>
              <div class="form-group">
                <label>Rate Per Liter *</label>
                <input type="number" [(ngModel)]="newFuel.ratePerLiter" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Current Odometer (km) *</label>
                <input type="number" [(ngModel)]="newFuel.odometerKm" class="form-input" />
              </div>
              <div class="form-group">
                <label>Receipt Number</label>
                <input type="text" [(ngModel)]="newFuel.receiptNumber" placeholder="e.g. RCPT-9812" class="form-input" />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showLogFuelModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveFuelLog()">Save Fuel Log</button>
          </div>
        </div>
      </div>

      <!-- MODAL: LOG MAINTENANCE -->
      <div *ngIf="showLogMaintenanceModal" class="modal-backdrop">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Log Fleet Servicing & Maintenance</h3>
            <button class="btn-close" (click)="showLogMaintenanceModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Vehicle *</label>
                <select [(ngModel)]="newMaintenance.vehicleId" class="form-input">
                  <option *ngFor="let v of vehicles()" [value]="v.id">{{ v.vehicleNumber }} ({{ v.plateNumber }})</option>
                </select>
              </div>
              <div class="form-group">
                <label>Maintenance Date *</label>
                <input type="date" [(ngModel)]="newMaintenance.maintenanceDate" class="form-input" />
              </div>
              <div class="form-group">
                <label>Service Type *</label>
                <input type="text" [(ngModel)]="newMaintenance.serviceType" placeholder="e.g. 20,000 km Major Service" class="form-input" />
              </div>
              <div class="form-group">
                <label>Service Cost ($) *</label>
                <input type="number" [(ngModel)]="newMaintenance.cost" step="0.01" class="form-input" />
              </div>
              <div class="form-group">
                <label>Odometer at Service (km) *</label>
                <input type="number" [(ngModel)]="newMaintenance.odometerKm" class="form-input" />
              </div>
              <div class="form-group">
                <label>Service Provider / Workshop *</label>
                <input type="text" [(ngModel)]="newMaintenance.serviceProviderName" placeholder="e.g. Kenworth Service Center" class="form-input" />
              </div>
              <div class="form-group">
                <label>Invoice Number</label>
                <input type="text" [(ngModel)]="newMaintenance.invoiceNumber" placeholder="e.g. INV-KW-8812" class="form-input" />
              </div>
            </div>
            <div class="form-group full-width">
              <label>Work Description / Details</label>
              <textarea [(ngModel)]="newMaintenance.description" rows="2" class="form-input" placeholder="Oil change, brake shoe replacement, wheel alignment..."></textarea>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showLogMaintenanceModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveMaintenanceRecord()">Save Record</button>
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
      background: rgba(59, 130, 246, 0.1);
      padding: 0.6rem;
      border-radius: 12px;
      border: 1px solid rgba(59, 130, 246, 0.2);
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
    .stat-card.stat-warning { border-left: 4px solid #f59e0b; }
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
    .tab-btn:hover {
      color: #0f172a;
    }
    .tab-btn.active {
      color: #2563eb;
      border-bottom-color: #2563eb;
    }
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
    .data-table tr:hover {
      background: #f8fafc;
    }
    .cell-main {
      display: flex;
      flex-direction: column;
      gap: 0.2rem;
    }
    .font-bold { font-weight: 600; }
    .font-mono { font-family: monospace; }
    .sub-text { font-size: 0.75rem; color: #64748b; }
    .metric-line { font-weight: 600; font-size: 0.85rem; display: block; }
    .badge-tag {
      font-size: 0.7rem;
      background: #f1f5f9;
      padding: 0.15rem 0.4rem;
      border-radius: 4px;
      color: #334155;
      width: fit-content;
      font-weight: 500;
    }
    .status-badge {
      display: inline-block;
      padding: 0.25rem 0.6rem;
      border-radius: 9999px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-available, .badge-success { background: #dcfce7; color: #15803d; }
    .badge-dispatched, .badge-info { background: #e0f2fe; color: #0369a1; }
    .badge-maintenance, .badge-warning { background: #fef3c7; color: #b45309; }
    .badge-decommissioned, .badge-danger { background: #fee2e2; color: #b91c1c; }
    .compliance-tags {
      display: flex;
      flex-direction: column;
      gap: 0.2rem;
    }
    .mini-badge {
      font-size: 0.7rem;
      padding: 0.1rem 0.35rem;
      border-radius: 4px;
      width: fit-content;
    }
    .badge-ok { background: #e2e8f0; color: #334155; }
    .badge-warn { background: #fee2e2; color: #b91c1c; font-weight: 600; }
    .empty-state {
      text-align: center;
      padding: 2.5rem;
      color: #94a3b8;
    }
    .action-buttons {
      display: flex;
      gap: 0.3rem;
      justify-content: flex-end;
    }
    .btn-icon {
      background: none;
      border: 1px solid #e2e8f0;
      border-radius: 6px;
      padding: 0.3rem 0.5rem;
      cursor: pointer;
      transition: all 0.15s ease;
    }
    .btn-icon:hover { background: #f1f5f9; }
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
    .btn-primary { background: #2563eb; color: #ffffff; }
    .btn-primary:hover { background: #1d4ed8; }
    .btn-secondary { background: #f1f5f9; color: #0f172a; border: 1px solid #cbd5e1; }
    .btn-secondary:hover { background: #e2e8f0; }
    .btn-outline { background: #ffffff; border: 1px solid #cbd5e1; color: #334155; }
    .btn-outline:hover { background: #f8fafc; }
    .btn-sm { padding: 0.3rem 0.6rem; font-size: 0.75rem; }
    .text-right { text-align: right; }
    .text-success { color: #16a34a; }
    .text-warning { color: #d97706; }
    .text-muted { color: #94a3b8; }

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
export class FleetManagementComponent implements OnInit {
  private readonly logisticsService = inject(LogisticsService);
  private readonly toastService = inject(ToastService);

  readonly VehicleType = VehicleType;
  readonly VehicleStatus = VehicleStatus;
  readonly DriverStatus = DriverStatus;
  readonly LicenseType = LicenseType;
  readonly FuelType = FuelType;

  activeTab: 'vehicles' | 'drivers' | 'fuel' | 'maintenance' = 'vehicles';

  // Signals
  vehicles = signal<VehicleDto[]>([]);
  drivers = signal<DriverDto[]>([]);
  fuelLogs = signal<FuelLogDto[]>([]);
  maintenanceRecords = signal<FleetMaintenanceRecordDto[]>([]);

  // Search & Filter
  vehicleSearch = '';
  vehicleStatusFilter: VehicleStatus | null = null;

  // Modals state
  showCreateVehicleModal = false;
  showCreateDriverModal = false;
  showLogFuelModal = false;
  showLogMaintenanceModal = false;

  // Form states
  newVehicle: CreateVehicleRequest = {
    vehicleNumber: '',
    plateNumber: '',
    vehicleType: VehicleType.Truck,
    make: '',
    model: '',
    year: new Date().getFullYear(),
    fuelType: FuelType.Diesel,
    payloadCapacityKg: 15000,
    volumeCapacityCbm: 50,
    currentOdometerKm: 0
  };

  newDriver: CreateDriverRequest = {
    driverCode: '',
    fullName: '',
    contactPhone: '',
    licenseNumber: '',
    licenseType: LicenseType.HeavyCommercial,
    licenseExpiryDate: ''
  };

  newFuel: LogFuelRequest = {
    vehicleId: '',
    driverId: '',
    logDate: new Date().toISOString().substring(0, 10),
    fuelQuantityLiters: 100,
    ratePerLiter: 1.50,
    odometerKm: 0,
    fuelStationName: ''
  };

  newMaintenance: LogFleetMaintenanceRequest = {
    vehicleId: '',
    maintenanceDate: new Date().toISOString().substring(0, 10),
    serviceType: '',
    cost: 250,
    odometerKm: 0,
    serviceProviderName: ''
  };

  ngOnInit(): void {
    this.loadAllData();
  }

  loadAllData(): void {
    this.loadVehicles();
    this.loadDrivers();
    this.loadFuelLogs();
    this.loadMaintenanceRecords();
  }

  loadVehicles(): void {
    this.logisticsService.getVehicles().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.vehicles.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load fleet vehicles.')
    });
  }

  loadDrivers(): void {
    this.logisticsService.getDrivers().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.drivers.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load driver roster.')
    });
  }

  loadFuelLogs(): void {
    this.logisticsService.getFuelLogs().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.fuelLogs.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load fuel logs.')
    });
  }

  loadMaintenanceRecords(): void {
    this.logisticsService.getMaintenanceRecords().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.maintenanceRecords.set(res.data);
        }
      },
      error: err => this.toastService.error('Failed to load maintenance records.')
    });
  }

  // Filtered vehicles
  filteredVehicles(): VehicleDto[] {
    return this.vehicles().filter(v => {
      const matchSearch =
        !this.vehicleSearch ||
        v.vehicleNumber.toLowerCase().includes(this.vehicleSearch.toLowerCase()) ||
        v.plateNumber.toLowerCase().includes(this.vehicleSearch.toLowerCase()) ||
        v.make.toLowerCase().includes(this.vehicleSearch.toLowerCase()) ||
        v.model.toLowerCase().includes(this.vehicleSearch.toLowerCase());

      const matchStatus = this.vehicleStatusFilter === null || v.status === this.vehicleStatusFilter;

      return matchSearch && matchStatus;
    });
  }

  // Metrics
  getAvailableVehiclesCount(): number {
    return this.vehicles().filter(v => v.status === VehicleStatus.Available).length;
  }

  getDispatchedVehiclesCount(): number {
    return this.vehicles().filter(v => v.status === VehicleStatus.Dispatched).length;
  }

  getMaintenanceVehiclesCount(): number {
    return this.vehicles().filter(v => v.status === VehicleStatus.InMaintenance).length;
  }

  getAvailableDriversCount(): number {
    return this.drivers().filter(d => d.status === DriverStatus.Available).length;
  }

  getTotalFuelCost(): number {
    return this.fuelLogs().reduce((acc, curr) => acc + curr.totalCost, 0);
  }

  // Status transitions
  setVehicleStatus(id: string, status: VehicleStatus): void {
    this.logisticsService.setVehicleStatus(id, status).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Vehicle status updated successfully.');
          this.loadVehicles();
        }
      },
      error: err => this.toastService.error('Failed to update vehicle status.')
    });
  }

  setDriverStatus(id: string, status: DriverStatus): void {
    this.logisticsService.setDriverStatus(id, status).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Driver status updated successfully.');
          this.loadDrivers();
        }
      },
      error: err => this.toastService.error('Failed to update driver status.')
    });
  }

  // Modals opening
  openCreateVehicleModal(): void {
    this.newVehicle = {
      vehicleNumber: '',
      plateNumber: '',
      vehicleType: VehicleType.Truck,
      make: '',
      model: '',
      year: new Date().getFullYear(),
      fuelType: FuelType.Diesel,
      payloadCapacityKg: 15000,
      volumeCapacityCbm: 50,
      currentOdometerKm: 0
    };
    this.showCreateVehicleModal = true;
  }

  openCreateDriverModal(): void {
    this.newDriver = {
      driverCode: '',
      fullName: '',
      contactPhone: '',
      licenseNumber: '',
      licenseType: LicenseType.HeavyCommercial,
      licenseExpiryDate: ''
    };
    this.showCreateDriverModal = true;
  }

  openLogFuelModal(): void {
    const defaultVehicle = this.vehicles()[0]?.id || '';
    const defaultDriver = this.drivers()[0]?.id || '';
    this.newFuel = {
      vehicleId: defaultVehicle,
      driverId: defaultDriver,
      logDate: new Date().toISOString().substring(0, 10),
      fuelQuantityLiters: 100,
      ratePerLiter: 1.50,
      odometerKm: this.vehicles()[0]?.currentOdometerKm || 0,
      fuelStationName: ''
    };
    this.showLogFuelModal = true;
  }

  openLogMaintenanceModal(): void {
    const defaultVehicle = this.vehicles()[0]?.id || '';
    this.newMaintenance = {
      vehicleId: defaultVehicle,
      maintenanceDate: new Date().toISOString().substring(0, 10),
      serviceType: '',
      cost: 250,
      odometerKm: this.vehicles()[0]?.currentOdometerKm || 0,
      serviceProviderName: ''
    };
    this.showLogMaintenanceModal = true;
  }

  // Saves
  saveVehicle(): void {
    if (!this.newVehicle.vehicleNumber || !this.newVehicle.plateNumber) {
      this.toastService.warning('Vehicle number and license plate are required.');
      return;
    }
    this.logisticsService.createVehicle(this.newVehicle).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Vehicle registered to fleet successfully.');
          this.showCreateVehicleModal = false;
          this.loadVehicles();
        }
      },
      error: err => this.toastService.error('Failed to register vehicle.')
    });
  }

  saveDriver(): void {
    if (!this.newDriver.driverCode || !this.newDriver.fullName || !this.newDriver.licenseNumber) {
      this.toastService.warning('Driver code, name, and license number are required.');
      return;
    }
    this.logisticsService.createDriver(this.newDriver).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Commercial driver registered successfully.');
          this.showCreateDriverModal = false;
          this.loadDrivers();
        }
      },
      error: err => this.toastService.error('Failed to register driver.')
    });
  }

  saveFuelLog(): void {
    if (!this.newFuel.vehicleId || !this.newFuel.driverId || !this.newFuel.fuelStationName) {
      this.toastService.warning('Vehicle, driver, and station name are required.');
      return;
    }
    this.logisticsService.logFuel(this.newFuel).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Fuel log recorded successfully.');
          this.showLogFuelModal = false;
          this.loadFuelLogs();
          this.loadVehicles();
        }
      },
      error: err => this.toastService.error('Failed to log fuel.')
    });
  }

  saveMaintenanceRecord(): void {
    if (!this.newMaintenance.vehicleId || !this.newMaintenance.serviceType || !this.newMaintenance.serviceProviderName) {
      this.toastService.warning('Vehicle, service type, and provider name are required.');
      return;
    }
    this.logisticsService.logMaintenance(this.newMaintenance).subscribe({
      next: res => {
        if (res.success) {
          this.toastService.success('Fleet maintenance record saved.');
          this.showLogMaintenanceModal = false;
          this.loadMaintenanceRecords();
        }
      },
      error: err => this.toastService.error('Failed to log maintenance.')
    });
  }

  // Display Helpers
  getVehicleTypeName(type: VehicleType): string {
    switch (type) {
      case VehicleType.Truck: return 'Truck';
      case VehicleType.Trailer: return 'Trailer';
      case VehicleType.Van: return 'Cargo Van';
      case VehicleType.ContainerCarrier: return 'Container Carrier';
      case VehicleType.Tanker: return 'Tanker';
      case VehicleType.Flatbed: return 'Flatbed';
      default: return 'Other';
    }
  }

  getFuelTypeName(type: FuelType): string {
    switch (type) {
      case FuelType.Diesel: return 'Diesel';
      case FuelType.Electric: return 'Electric (EV)';
      case FuelType.CNG: return 'CNG';
      case FuelType.Petrol: return 'Petrol';
      default: return 'Diesel';
    }
  }

  getLicenseTypeName(type: LicenseType): string {
    switch (type) {
      case LicenseType.HeavyCommercial: return 'Heavy Commercial (CDL-A)';
      case LicenseType.MediumCommercial: return 'Medium Commercial (CDL-B)';
      case LicenseType.LightCommercial: return 'Light Commercial (CDL-C)';
      default: return 'Commercial';
    }
  }

  getVehicleStatusName(status: VehicleStatus): string {
    switch (status) {
      case VehicleStatus.Available: return 'Available';
      case VehicleStatus.Dispatched: return 'Dispatched';
      case VehicleStatus.InMaintenance: return 'Maintenance';
      case VehicleStatus.Decommissioned: return 'Decommissioned';
      default: return 'Unknown';
    }
  }

  getVehicleStatusClass(status: VehicleStatus): string {
    switch (status) {
      case VehicleStatus.Available: return 'badge-available';
      case VehicleStatus.Dispatched: return 'badge-dispatched';
      case VehicleStatus.InMaintenance: return 'badge-maintenance';
      case VehicleStatus.Decommissioned: return 'badge-decommissioned';
      default: return '';
    }
  }

  getDriverStatusName(status: DriverStatus): string {
    switch (status) {
      case DriverStatus.Available: return 'Available';
      case DriverStatus.OnTrip: return 'On Trip';
      case DriverStatus.OnLeave: return 'On Leave';
      case DriverStatus.Suspended: return 'Suspended';
      default: return 'Unknown';
    }
  }

  getDriverStatusClass(status: DriverStatus): string {
    switch (status) {
      case DriverStatus.Available: return 'badge-available';
      case DriverStatus.OnTrip: return 'badge-dispatched';
      case DriverStatus.OnLeave: return 'badge-warning';
      case DriverStatus.Suspended: return 'badge-decommissioned';
      default: return '';
    }
  }

  isDateValid(dateString?: string): boolean {
    if (!dateString) return true;
    return new Date(dateString) > new Date();
  }
}
