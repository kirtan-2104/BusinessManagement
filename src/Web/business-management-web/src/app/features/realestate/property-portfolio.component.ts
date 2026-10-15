import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RealEstateService } from '../../core/services/realestate.service';
import { ToastService } from '../../core/services/toast.service';
import {
  PropertyDto,
  PropertyUnitDto,
  PropertyType,
  UnitType,
  UnitStatus,
  CreatePropertyRequest,
  CreatePropertyUnitRequest
} from '../../core/models/realestate.models';

@Component({
  selector: 'app-property-portfolio',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="realestate-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🏢</span>
            <div>
              <h1 class="page-title">Property Portfolio & Assets</h1>
              <p class="page-subtitle">Track commercial complexes, residential buildings, units, occupancy, and lease status</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadProperties()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-primary" (click)="openCreatePropertyModal()">
            <span class="icon">➕</span> Add Property
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Properties</span>
          <span class="stat-value">{{ properties().length }}</span>
          <span class="stat-desc">Managed buildings & complexes</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Total Units</span>
          <span class="stat-value">{{ getTotalUnitsCount() }}</span>
          <span class="stat-desc">Commercial & residential units</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Occupied Units</span>
          <span class="stat-value">{{ getOccupiedUnitsCount() }}</span>
          <span class="stat-desc">Currently leased spaces</span>
        </div>
        <div class="stat-card" [class.stat-success]="getOverallOccupancy() >= 75" [class.stat-warning]="getOverallOccupancy() < 75 && getOverallOccupancy() >= 50" [class.stat-danger]="getOverallOccupancy() < 50">
          <span class="stat-label">Portfolio Occupancy</span>
          <span class="stat-value">{{ getOverallOccupancy() | number:'1.1-1' }}%</span>
          <div class="mini-progress-bar">
            <div class="progress-fill" [style.width.%]="getOverallOccupancy()"></div>
          </div>
        </div>
        <div class="stat-card stat-primary">
          <span class="stat-label">Total Area</span>
          <span class="stat-value">{{ getTotalAreaSqFt() | number:'1.0-0' }}</span>
          <span class="stat-desc">Square footage leasable</span>
        </div>
      </div>

      <!-- FILTER & SEARCH BAR -->
      <div class="filter-bar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="input-search"
            placeholder="Search by property name, code, city, address..."
            [(ngModel)]="searchQuery" />
        </div>

        <div class="filter-pills">
          <button
            class="filter-pill"
            [class.active]="selectedTypeFilter === null"
            (click)="selectedTypeFilter = null">
            All Types
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedTypeFilter === PropertyType.Commercial"
            (click)="selectedTypeFilter = PropertyType.Commercial">
            Commercial
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedTypeFilter === PropertyType.Residential"
            (click)="selectedTypeFilter = PropertyType.Residential">
            Residential
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedTypeFilter === PropertyType.Industrial"
            (click)="selectedTypeFilter = PropertyType.Industrial">
            Industrial
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedTypeFilter === PropertyType.MixedUse"
            (click)="selectedTypeFilter = PropertyType.MixedUse">
            Mixed Use
          </button>
        </div>
      </div>

      <!-- PROPERTY CARDS GRID -->
      <div class="properties-grid" *ngIf="filteredProperties().length > 0; else noProperties">
        <div class="property-card" *ngFor="let prop of filteredProperties()" [class.selected]="selectedProperty()?.id === prop.id">
          <div class="card-header">
            <div class="prop-title-block">
              <span class="prop-code">{{ prop.propertyCode }}</span>
              <h2 class="prop-name">{{ prop.name }}</h2>
              <span class="prop-type-badge badge-{{ getPropertyTypeName(prop.type).toLowerCase() }}">
                {{ getPropertyTypeName(prop.type) }}
              </span>
            </div>
            <div class="occupancy-badge" [class.badge-high]="prop.occupancyRatePercentage >= 80" [class.badge-mid]="prop.occupancyRatePercentage < 80 && prop.occupancyRatePercentage >= 50" [class.badge-low]="prop.occupancyRatePercentage < 50">
              {{ prop.occupancyRatePercentage | number:'1.0-0' }}% Leased
            </div>
          </div>

          <div class="prop-location">
            <span class="loc-icon">📍</span> {{ prop.address }}, {{ prop.city }}, {{ prop.state }} {{ prop.postalCode }}
          </div>

          <div class="prop-stats">
            <div class="stat-item">
              <span class="label">Total Units</span>
              <span class="val">{{ prop.totalUnits }}</span>
            </div>
            <div class="stat-item">
              <span class="label">Occupied</span>
              <span class="val">{{ prop.occupiedUnits }}</span>
            </div>
            <div class="stat-item">
              <span class="label">Vacant</span>
              <span class="val">{{ prop.totalUnits - prop.occupiedUnits }}</span>
            </div>
            <div class="stat-item">
              <span class="label">Area</span>
              <span class="val">{{ prop.totalAreaSqFt | number:'1.0-0' }} sq ft</span>
            </div>
          </div>

          <div class="occupancy-bar-container">
            <div class="occupancy-progress-bar">
              <div class="bar-fill" [style.width.%]="prop.occupancyRatePercentage"></div>
            </div>
          </div>

          <div class="card-actions">
            <button class="btn btn-sm btn-outline" (click)="toggleUnitsDrawer(prop)">
              <span>{{ selectedProperty()?.id === prop.id ? 'Hide Units' : 'View Units (' + prop.totalUnits + ')' }}</span>
            </button>
            <button class="btn btn-sm btn-primary" (click)="openAddUnitModal(prop)">
              <span>➕ Add Unit</span>
            </button>
          </div>
        </div>
      </div>

      <ng-template #noProperties>
        <div class="empty-state">
          <span class="empty-icon">🏢</span>
          <h3>No Properties Found</h3>
          <p>Get started by registering your first building, commercial park, or residential complex.</p>
          <button class="btn btn-primary" (click)="openCreatePropertyModal()">
            Register First Property
          </button>
        </div>
      </ng-template>

      <!-- UNITS DRAWER / SECTION (When a property is selected) -->
      <section class="units-section" *ngIf="selectedProperty() as prop">
        <div class="units-header">
          <div class="units-header-title">
            <h3>Units & Tenants in {{ prop.name }}</h3>
            <span class="badge badge-info">{{ prop.units.length }} Units</span>
          </div>
          <button class="btn btn-sm btn-primary" (click)="openAddUnitModal(prop)">
            <span>➕ Add Unit to {{ prop.propertyCode }}</span>
          </button>
        </div>

        <div class="units-table-wrapper" *ngIf="prop.units.length > 0; else noUnits">
          <table class="data-table">
            <thead>
              <tr>
                <th>Unit #</th>
                <th>Floor</th>
                <th>Type</th>
                <th>Area (sq ft)</th>
                <th>Base Monthly Rent</th>
                <th>Status</th>
                <th>Current Tenant</th>
                <th>Lease Status</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let u of prop.units">
                <td class="font-bold">{{ u.unitNumber }}</td>
                <td>Floor {{ u.floorNumber }}</td>
                <td>
                  <span class="unit-type-tag">{{ getUnitTypeName(u.unitType) }}</span>
                </td>
                <td>{{ u.areaSqFt | number:'1.0-0' }}</td>
                <td class="font-bold text-success">\${{ u.baseRentAmount | number:'1.2-2' }}</td>
                <td>
                  <span class="status-badge status-{{ getUnitStatusName(u.status).toLowerCase() }}">
                    {{ getUnitStatusName(u.status) }}
                  </span>
                </td>
                <td>
                  <span *ngIf="u.currentTenantName" class="tenant-tag">👤 {{ u.currentTenantName }}</span>
                  <span *ngIf="!u.currentTenantName" class="text-muted">—</span>
                </td>
                <td>
                  <span *ngIf="u.currentLeaseId" class="badge badge-success">Active Lease</span>
                  <span *ngIf="!u.currentLeaseId" class="badge badge-secondary">No Lease</span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <ng-template #noUnits>
          <div class="empty-units-state">
            <p>No units added to this property yet. Click "Add Unit" to set up offices, apartments, or shops.</p>
          </div>
        </ng-template>
      </section>

      <!-- MODAL: CREATE PROPERTY -->
      <div class="modal-backdrop" *ngIf="showCreateModal">
        <div class="modal-content">
          <div class="modal-header">
            <h2>Add New Property</h2>
            <button class="btn-close" (click)="showCreateModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Property Code *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.propertyCode" placeholder="e.g. PROP-NYC-01" />
              </div>
              <div class="form-group">
                <label>Property Name *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.name" placeholder="e.g. Empire Business Complex" />
              </div>
              <div class="form-group">
                <label>Property Type *</label>
                <select class="form-control" [(ngModel)]="newProperty.type">
                  <option [ngValue]="PropertyType.Commercial">Commercial</option>
                  <option [ngValue]="PropertyType.Residential">Residential</option>
                  <option [ngValue]="PropertyType.Industrial">Industrial</option>
                  <option [ngValue]="PropertyType.MixedUse">Mixed Use</option>
                  <option [ngValue]="PropertyType.Land">Land</option>
                </select>
              </div>
              <div class="form-group">
                <label>Total Leasable Area (Sq Ft) *</label>
                <input type="number" class="form-control" [(ngModel)]="newProperty.totalAreaSqFt" />
              </div>
              <div class="form-group full-width">
                <label>Street Address *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.address" placeholder="e.g. 350 5th Avenue" />
              </div>
              <div class="form-group">
                <label>City *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.city" placeholder="New York" />
              </div>
              <div class="form-group">
                <label>State / Province *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.state" placeholder="NY" />
              </div>
              <div class="form-group">
                <label>Postal Code *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.postalCode" placeholder="10118" />
              </div>
              <div class="form-group">
                <label>Country *</label>
                <input type="text" class="form-control" [(ngModel)]="newProperty.country" placeholder="USA" />
              </div>
              <div class="form-group full-width">
                <label>Notes / Amenities</label>
                <textarea class="form-control" rows="2" [(ngModel)]="newProperty.notes" placeholder="Central HVAC, 24/7 security, underground parking..."></textarea>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showCreateModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveProperty()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Saving...' : 'Create Property' }}
            </button>
          </div>
        </div>
      </div>

      <!-- MODAL: ADD UNIT -->
      <div class="modal-backdrop" *ngIf="showAddUnitModal && propertyForNewUnit">
        <div class="modal-content modal-sm">
          <div class="modal-header">
            <h2>Add Unit to {{ propertyForNewUnit.name }}</h2>
            <button class="btn-close" (click)="showAddUnitModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Unit / Suite Number *</label>
                <input type="text" class="form-control" [(ngModel)]="newUnit.unitNumber" placeholder="e.g. Suite 402, Shop 10" />
              </div>
              <div class="form-group">
                <label>Floor Number *</label>
                <input type="number" class="form-control" [(ngModel)]="newUnit.floorNumber" />
              </div>
              <div class="form-group">
                <label>Unit Type *</label>
                <select class="form-control" [(ngModel)]="newUnit.unitType">
                  <option [ngValue]="UnitType.Office">Office</option>
                  <option [ngValue]="UnitType.RetailShop">Retail Shop</option>
                  <option [ngValue]="UnitType.Apartment">Apartment</option>
                  <option [ngValue]="UnitType.Warehouse">Warehouse</option>
                  <option [ngValue]="UnitType.ParkingBay">Parking Bay</option>
                </select>
              </div>
              <div class="form-group">
                <label>Area (Sq Ft) *</label>
                <input type="number" class="form-control" [(ngModel)]="newUnit.areaSqFt" />
              </div>
              <div class="form-group full-width">
                <label>Base Monthly Rent ($) *</label>
                <input type="number" class="form-control" [(ngModel)]="newUnit.baseRentAmount" />
              </div>
              <div class="form-group full-width">
                <label>Notes</label>
                <input type="text" class="form-control" [(ngModel)]="newUnit.notes" placeholder="Corner office, sea facing..." />
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showAddUnitModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="saveUnit()" [disabled]="isSubmitting">
              {{ isSubmitting ? 'Adding...' : 'Add Unit' }}
            </button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .realestate-container {
      padding: 1.5rem;
      max-width: 1400px;
      margin: 0 auto;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 2rem;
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

    /* STATS ROW */
    .stats-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 1.25rem;
      margin-bottom: 2rem;
    }

    .stat-card {
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 12px;
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
      box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.2);
    }

    .stat-label {
      font-size: 0.825rem;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-muted, #94a3b8);
      margin-bottom: 0.5rem;
    }

    .stat-value {
      font-size: 1.75rem;
      font-weight: 700;
      color: var(--text-main, #f8fafc);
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

    .mini-progress-bar {
      height: 6px;
      background: rgba(255, 255, 255, 0.1);
      border-radius: 3px;
      margin-top: 0.5rem;
      overflow: hidden;
    }

    .progress-fill {
      height: 100%;
      background: #34d399;
      border-radius: 3px;
    }

    /* FILTER BAR */
    .filter-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 1rem;
      margin-bottom: 1.75rem;
      flex-wrap: wrap;
    }

    .search-box {
      display: flex;
      align-items: center;
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 8px;
      padding: 0.5rem 1rem;
      flex: 1;
      min-width: 280px;
      max-width: 480px;
    }

    .search-icon {
      margin-right: 0.5rem;
    }

    .input-search {
      background: transparent;
      border: none;
      color: #fff;
      font-size: 0.9rem;
      outline: none;
      width: 100%;
    }

    .filter-pills {
      display: flex;
      gap: 0.5rem;
      flex-wrap: wrap;
    }

    .filter-pill {
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      color: var(--text-muted, #94a3b8);
      padding: 0.4rem 0.85rem;
      border-radius: 20px;
      font-size: 0.825rem;
      cursor: pointer;
      transition: all 0.2s ease;
    }

    .filter-pill:hover, .filter-pill.active {
      background: rgba(14, 165, 233, 0.15);
      border-color: #0ea5e9;
      color: #38bdf8;
    }

    /* PROPERTIES GRID */
    .properties-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(360px, 1fr));
      gap: 1.5rem;
      margin-bottom: 2rem;
    }

    .property-card {
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 12px;
      padding: 1.5rem;
      display: flex;
      flex-direction: column;
      transition: transform 0.2s, box-shadow 0.2s, border-color 0.2s;
    }

    .property-card:hover {
      transform: translateY(-2px);
      box-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.3);
      border-color: #38bdf8;
    }

    .property-card.selected {
      border-color: #38bdf8;
      background: rgba(14, 165, 233, 0.05);
    }

    .card-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      margin-bottom: 0.75rem;
    }

    .prop-code {
      font-size: 0.75rem;
      font-weight: 700;
      color: #38bdf8;
      letter-spacing: 0.05em;
    }

    .prop-name {
      font-size: 1.25rem;
      font-weight: 600;
      margin: 0.2rem 0;
      color: var(--text-main, #f8fafc);
    }

    .prop-type-badge {
      display: inline-block;
      font-size: 0.725rem;
      font-weight: 600;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      text-transform: uppercase;
      background: rgba(255, 255, 255, 0.1);
      color: #e2e8f0;
    }

    .badge-commercial { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .badge-residential { background: rgba(52, 211, 153, 0.15); color: #34d399; }
    .badge-industrial { background: rgba(251, 191, 36, 0.15); color: #fbbf24; }
    .badge-mixeduse { background: rgba(167, 139, 250, 0.15); color: #a78bfa; }

    .occupancy-badge {
      font-size: 0.8rem;
      font-weight: 700;
      padding: 0.35rem 0.65rem;
      border-radius: 20px;
    }

    .badge-high { background: rgba(52, 211, 153, 0.15); color: #34d399; }
    .badge-mid { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }
    .badge-low { background: rgba(248, 113, 113, 0.15); color: #f87171; }

    .prop-location {
      font-size: 0.85rem;
      color: var(--text-muted, #94a3b8);
      margin-bottom: 1.25rem;
    }

    .prop-stats {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 0.5rem;
      background: rgba(0, 0, 0, 0.25);
      border-radius: 8px;
      padding: 0.75rem;
      margin-bottom: 1rem;
      text-align: center;
    }

    .stat-item .label {
      font-size: 0.7rem;
      color: var(--text-muted, #94a3b8);
      display: block;
    }

    .stat-item .val {
      font-size: 0.95rem;
      font-weight: 700;
      color: #fff;
    }

    .occupancy-bar-container {
      margin-bottom: 1.25rem;
    }

    .occupancy-progress-bar {
      height: 6px;
      background: rgba(255, 255, 255, 0.1);
      border-radius: 3px;
      overflow: hidden;
    }

    .bar-fill {
      height: 100%;
      background: #38bdf8;
      border-radius: 3px;
    }

    .card-actions {
      display: flex;
      justify-content: space-between;
      gap: 0.75rem;
      margin-top: auto;
    }

    /* UNITS SECTION */
    .units-section {
      background: var(--surface-card, #18181b);
      border: 1px solid var(--border-color, #27272a);
      border-radius: 12px;
      padding: 1.5rem;
      margin-top: 2rem;
      box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.2);
    }

    .units-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.25rem;
    }

    .units-header-title {
      display: flex;
      align-items: center;
      gap: 0.75rem;
    }

    .units-header-title h3 {
      margin: 0;
      font-size: 1.2rem;
      color: #fff;
    }

    .units-table-wrapper {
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

    .unit-type-tag {
      background: rgba(255, 255, 255, 0.08);
      padding: 0.2rem 0.5rem;
      border-radius: 4px;
      font-size: 0.8rem;
    }

    .status-badge {
      display: inline-block;
      padding: 0.2rem 0.6rem;
      border-radius: 12px;
      font-size: 0.75rem;
      font-weight: 600;
    }

    .status-available { background: rgba(52, 211, 153, 0.15); color: #34d399; }
    .status-occupied { background: rgba(167, 139, 250, 0.15); color: #a78bfa; }
    .status-undermaintenance { background: rgba(251, 191, 36, 0.15); color: #fbbf24; }
    .status-reserved { background: rgba(56, 189, 248, 0.15); color: #38bdf8; }

    .tenant-tag {
      color: #a78bfa;
      font-weight: 500;
    }

    .empty-state, .empty-units-state {
      text-align: center;
      padding: 3rem 1.5rem;
      background: var(--surface-card, #18181b);
      border: 1px dashed var(--border-color, #27272a);
      border-radius: 12px;
    }

    .empty-icon {
      font-size: 3rem;
      margin-bottom: 1rem;
      display: inline-block;
    }

    /* BUTTONS */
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
      transition: all 0.2s;
    }

    .btn-primary {
      background: #0ea5e9;
      color: #fff;
    }

    .btn-primary:hover {
      background: #0284c7;
    }

    .btn-secondary {
      background: rgba(255, 255, 255, 0.08);
      color: #fff;
      border: 1px solid var(--border-color, #27272a);
    }

    .btn-secondary:hover {
      background: rgba(255, 255, 255, 0.15);
    }

    .btn-outline {
      background: transparent;
      color: #38bdf8;
      border: 1px solid #0ea5e9;
    }

    .btn-outline:hover {
      background: rgba(14, 165, 233, 0.1);
    }

    .btn-sm {
      padding: 0.35rem 0.75rem;
      font-size: 0.8rem;
    }

    /* MODAL */
    .modal-backdrop {
      position: fixed;
      top: 0;
      left: 0;
      width: 100vw;
      height: 100vh;
      background: rgba(0, 0, 0, 0.75);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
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
      box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
    }

    .modal-sm {
      max-width: 480px;
    }

    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 1.25rem 1.5rem;
      border-bottom: 1px solid #27272a;
    }

    .modal-header h2 {
      margin: 0;
      font-size: 1.25rem;
      color: #fff;
    }

    .btn-close {
      background: transparent;
      border: none;
      color: #94a3b8;
      font-size: 1.25rem;
      cursor: pointer;
    }

    .modal-body {
      padding: 1.5rem;
    }

    .form-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1rem;
    }

    .full-width {
      grid-column: 1 / -1;
    }

    .form-group label {
      display: block;
      font-size: 0.8rem;
      font-weight: 600;
      color: #94a3b8;
      margin-bottom: 0.35rem;
    }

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

    .form-control:focus {
      border-color: #0ea5e9;
      outline: none;
    }

    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 0.75rem;
      padding: 1.25rem 1.5rem;
      border-top: 1px solid #27272a;
    }

    .font-bold { font-weight: 700; }
    .text-success { color: #34d399; }
    .text-muted { color: #64748b; }
    .badge {
      padding: 0.2rem 0.5rem;
      border-radius: 4px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-info { background: rgba(14, 165, 233, 0.2); color: #38bdf8; }
    .badge-success { background: rgba(52, 211, 153, 0.2); color: #34d399; }
    .badge-secondary { background: rgba(255, 255, 255, 0.1); color: #94a3b8; }
  `]
})
export class PropertyPortfolioComponent implements OnInit {
  private readonly realEstateService = inject(RealEstateService);
  private readonly toastService = inject(ToastService);

  readonly PropertyType = PropertyType;
  readonly UnitType = UnitType;
  readonly UnitStatus = UnitStatus;

  properties = signal<PropertyDto[]>([]);
  selectedProperty = signal<PropertyDto | null>(null);

  searchQuery = '';
  selectedTypeFilter: PropertyType | null = null;
  isSubmitting = false;

  showCreateModal = false;
  showAddUnitModal = false;
  propertyForNewUnit: PropertyDto | null = null;

  newProperty: CreatePropertyRequest = {
    propertyCode: '',
    name: '',
    type: PropertyType.Commercial,
    address: '',
    city: '',
    state: '',
    postalCode: '',
    country: 'USA',
    totalAreaSqFt: 10000,
    notes: ''
  };

  newUnit: CreatePropertyUnitRequest = {
    unitNumber: '',
    floorNumber: 1,
    unitType: UnitType.Office,
    areaSqFt: 1000,
    baseRentAmount: 2500,
    notes: ''
  };

  ngOnInit(): void {
    this.loadProperties();
  }

  loadProperties(): void {
    this.realEstateService.getProperties().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.properties.set(res.data);
          if (this.selectedProperty()) {
            const updated = res.data.find(p => p.id === this.selectedProperty()?.id);
            if (updated) this.selectedProperty.set(updated);
          }
        }
      },
      error: () => this.toastService.error('Failed to load real estate properties')
    });
  }

  filteredProperties(): PropertyDto[] {
    let result = this.properties();
    if (this.selectedTypeFilter !== null) {
      result = result.filter(p => p.type === this.selectedTypeFilter);
    }
    if (this.searchQuery.trim()) {
      const q = this.searchQuery.toLowerCase();
      result = result.filter(p =>
        p.name.toLowerCase().includes(q) ||
        p.propertyCode.toLowerCase().includes(q) ||
        p.city.toLowerCase().includes(q) ||
        p.address.toLowerCase().includes(q)
      );
    }
    return result;
  }

  getTotalUnitsCount(): number {
    return this.properties().reduce((acc, p) => acc + p.totalUnits, 0);
  }

  getOccupiedUnitsCount(): number {
    return this.properties().reduce((acc, p) => acc + p.occupiedUnits, 0);
  }

  getOverallOccupancy(): number {
    const total = this.getTotalUnitsCount();
    if (total === 0) return 0;
    return (this.getOccupiedUnitsCount() / total) * 100;
  }

  getTotalAreaSqFt(): number {
    return this.properties().reduce((acc, p) => acc + p.totalAreaSqFt, 0);
  }

  toggleUnitsDrawer(prop: PropertyDto): void {
    if (this.selectedProperty()?.id === prop.id) {
      this.selectedProperty.set(null);
    } else {
      this.selectedProperty.set(prop);
    }
  }

  openCreatePropertyModal(): void {
    this.newProperty = {
      propertyCode: 'PROP-' + Math.floor(1000 + Math.random() * 9000),
      name: '',
      type: PropertyType.Commercial,
      address: '',
      city: '',
      state: '',
      postalCode: '',
      country: 'USA',
      totalAreaSqFt: 15000,
      notes: ''
    };
    this.showCreateModal = true;
  }

  saveProperty(): void {
    if (!this.newProperty.propertyCode || !this.newProperty.name || !this.newProperty.address) {
      this.toastService.warning('Please fill in required fields: Code, Name, Address');
      return;
    }

    this.isSubmitting = true;
    this.realEstateService.createProperty(this.newProperty).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        if (res.success) {
          this.toastService.success('Property registered successfully');
          this.showCreateModal = false;
          this.loadProperties();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to register property');
      }
    });
  }

  openAddUnitModal(prop: PropertyDto): void {
    this.propertyForNewUnit = prop;
    this.newUnit = {
      unitNumber: '',
      floorNumber: 1,
      unitType: prop.type === PropertyType.Residential ? UnitType.Apartment : UnitType.Office,
      areaSqFt: 1200,
      baseRentAmount: 3000,
      notes: ''
    };
    this.showAddUnitModal = true;
  }

  saveUnit(): void {
    if (!this.propertyForNewUnit || !this.newUnit.unitNumber) {
      this.toastService.warning('Unit number is required');
      return;
    }

    this.isSubmitting = true;
    this.realEstateService.addUnit(this.propertyForNewUnit.id, this.newUnit).subscribe({
      next: (res) => {
        this.isSubmitting = false;
        if (res.success) {
          this.toastService.success('Unit added to ' + this.propertyForNewUnit?.name);
          this.showAddUnitModal = false;
          this.loadProperties();
        }
      },
      error: () => {
        this.isSubmitting = false;
        this.toastService.error('Failed to add unit');
      }
    });
  }

  getPropertyTypeName(type: PropertyType): string {
    switch (type) {
      case PropertyType.Commercial: return 'Commercial';
      case PropertyType.Residential: return 'Residential';
      case PropertyType.Industrial: return 'Industrial';
      case PropertyType.MixedUse: return 'MixedUse';
      case PropertyType.Land: return 'Land';
      default: return 'Other';
    }
  }

  getUnitTypeName(type: UnitType): string {
    switch (type) {
      case UnitType.Office: return 'Office';
      case UnitType.RetailShop: return 'Retail Shop';
      case UnitType.Apartment: return 'Apartment';
      case UnitType.Warehouse: return 'Warehouse';
      case UnitType.ParkingBay: return 'Parking Bay';
      default: return 'Unit';
    }
  }

  getUnitStatusName(status: UnitStatus): string {
    switch (status) {
      case UnitStatus.Available: return 'Available';
      case UnitStatus.Occupied: return 'Occupied';
      case UnitStatus.Reserved: return 'Reserved';
      case UnitStatus.UnderMaintenance: return 'UnderMaintenance';
      default: return 'Unknown';
    }
  }
}
