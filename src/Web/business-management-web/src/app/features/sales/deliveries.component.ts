import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService } from '../../core/services/sales.service';
import { MasterDataService } from '../../core/services/master-data.service';
import {
  DeliveryNote,
  DeliveryStatus,
  CreateDeliveryNoteRequest,
  CreateDeliveryNoteItemRequest,
  SalesOrder
} from '../../core/models/sales.models';
import { Party, Product, Branch, Warehouse } from '../../core/models/master-data.models';

interface DeliveryItemForm {
  productId: string;
  dispatchedQty: number;
  unitCode: string;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

@Component({
  selector: 'app-sales-deliveries',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Delivery Notes & Dispatch Challans</h1>
          <p class="page-subtitle">Outward logistics, godown dispatch, and authoritative stock issue tracking</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="openCreateModal()" id="btn-create-dn">
            <span>+ Create Delivery Challan</span>
          </button>
        </div>
      </div>

      <!-- Filters & Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="filter-group">
          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadDeliveries()" id="select-status-filter">
            <option [ngValue]="null">All Statuses</option>
            <option [ngValue]="1">Draft</option>
            <option [ngValue]="2">Dispatched</option>
            <option [ngValue]="3">Cancelled</option>
          </select>

          <select class="form-control" [(ngModel)]="customerFilter" (change)="loadDeliveries()" id="select-customer-filter">
            <option [ngValue]="null">All Customers</option>
            <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }}</option>
          </select>

          <select class="form-control" [(ngModel)]="warehouseFilter" (change)="loadDeliveries()" id="select-warehouse-filter">
            <option [ngValue]="null">All Warehouses</option>
            <option *ngFor="let w of warehouses()" [ngValue]="w.id">{{ w.name }}</option>
          </select>
        </div>
      </div>

      <!-- Alerts -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
        <button class="close-btn" (click)="errorMessage.set(null)">×</button>
      </div>
      <div *ngIf="successMessage()" class="alert alert-success" style="margin-bottom: 20px;">
        {{ successMessage() }}
        <button class="close-btn" (click)="successMessage.set(null)">×</button>
      </div>

      <!-- Table Panel -->
      <div class="glass-panel table-container">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading delivery challans...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table">
          <thead>
            <tr>
              <th>Challan #</th>
              <th>Delivery Date</th>
              <th>Customer</th>
              <th>Origin Godown</th>
              <th>Order Ref</th>
              <th>Vehicle / Transporter</th>
              <th>Status</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let dn of deliveries()">
              <td>
                <span class="font-mono text-bold">{{ dn.deliveryNumber }}</span>
              </td>
              <td>{{ dn.deliveryDate | date:'mediumDate' }}</td>
              <td>{{ dn.customerName || 'N/A' }}</td>
              <td>{{ dn.warehouseName || 'N/A' }}</td>
              <td>
                <span *ngIf="dn.salesOrderNumber" class="font-mono text-dim">{{ dn.salesOrderNumber }}</span>
                <span *ngIf="!dn.salesOrderNumber" class="text-dim">Direct</span>
              </td>
              <td>
                <span *ngIf="dn.vehicleNumber">{{ dn.vehicleNumber }}</span>
                <span *ngIf="dn.transporterName" class="text-dim"> ({{ dn.transporterName }})</span>
                <span *ngIf="!dn.vehicleNumber && !dn.transporterName" class="text-dim">-</span>
              </td>
              <td>
                <span class="badge" [ngClass]="getStatusClass(dn.status)">
                  {{ dn.statusName }}
                </span>
              </td>
              <td>
                <div class="action-buttons">
                  <button class="btn-icon" (click)="viewDetails(dn)" title="View Details">👁️</button>
                  <button *ngIf="dn.status === 1" class="btn btn-sm btn-success" (click)="dispatchDelivery(dn)" title="Dispatch & Deduct Stock">
                    Dispatch
                  </button>
                  <button *ngIf="dn.status === 1" class="btn btn-sm btn-danger" (click)="cancelDelivery(dn)" title="Cancel">
                    Cancel
                  </button>
                </div>
              </td>
            </tr>
            <tr *ngIf="deliveries().length === 0">
              <td colspan="8" class="empty-state">No delivery notes found.</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Create Delivery Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Create Delivery Challan</h3>
            <button class="close-btn" (click)="closeModal()">×</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group">
                <label>Branch *</label>
                <select class="form-control" [(ngModel)]="newDelivery.branchId" (change)="onBranchChanged()">
                  <option *ngFor="let b of branches()" [ngValue]="b.id">{{ b.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Origin Warehouse (Godown) *</label>
                <select class="form-control" [(ngModel)]="newDelivery.warehouseId">
                  <option *ngFor="let w of filteredWarehouses()" [ngValue]="w.id">{{ w.name }} ({{ w.code }})</option>
                </select>
              </div>

              <div class="form-group">
                <label>Customer *</label>
                <select class="form-control" [(ngModel)]="newDelivery.customerId" (change)="onCustomerChanged()">
                  <option *ngFor="let c of customers()" [ngValue]="c.id">{{ c.name }}</option>
                </select>
              </div>

              <div class="form-group">
                <label>Delivery Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newDelivery.deliveryDate" />
              </div>

              <div class="form-group">
                <label>Link Sales Order (Optional)</label>
                <select class="form-control" [(ngModel)]="newDelivery.salesOrderId" (change)="onSalesOrderSelected()">
                  <option [ngValue]="null">-- None (Direct Dispatch) --</option>
                  <option *ngFor="let so of customerOrders()" [ngValue]="so.id">{{ so.orderNumber }} ({{ so.statusName }})</option>
                </select>
              </div>

              <div class="form-group">
                <label>Vehicle Number</label>
                <input type="text" class="form-control" [(ngModel)]="newDelivery.vehicleNumber" placeholder="e.g. MH-12-AB-1234" />
              </div>

              <div class="form-group">
                <label>Transporter Name</label>
                <input type="text" class="form-control" [(ngModel)]="newDelivery.transporterName" placeholder="e.g. BlueDart Logistics" />
              </div>

              <div class="form-group">
                <label>Notes</label>
                <input type="text" class="form-control" [(ngModel)]="newDelivery.notes" placeholder="Dispatch instructions..." />
              </div>
            </div>

            <!-- Line Items -->
            <div class="line-items-section" style="margin-top: 24px;">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px;">
                <h4 style="margin: 0;">Dispatched Items (Dual-Unit & Batches)</h4>
                <button class="btn btn-sm btn-secondary" (click)="addLineItem()">+ Add Item</button>
              </div>

              <table class="data-table compact-table">
                <thead>
                  <tr>
                    <th>Product</th>
                    <th style="width: 120px;">Dispatched Qty *</th>
                    <th style="width: 80px;">Unit</th>
                    <th style="width: 120px;">Secondary (Bags)</th>
                    <th style="width: 140px;">Batch / Lot #</th>
                    <th style="width: 40px;"></th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let item of deliveryItems; let i = index">
                    <td>
                      <select class="form-control" [(ngModel)]="item.productId" (change)="onProductSelected(item)">
                        <option *ngFor="let p of products()" [ngValue]="p.id">{{ p.name }} ({{ p.code }})</option>
                      </select>
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.dispatchedQty" min="0.01" step="0.01" />
                    </td>
                    <td>
                      <input type="text" class="form-control" [(ngModel)]="item.unitCode" readonly />
                    </td>
                    <td>
                      <input type="number" class="form-control" [(ngModel)]="item.secondaryQty" placeholder="Bags" />
                    </td>
                    <td>
                      <input type="text" class="form-control" [(ngModel)]="item.batchNumber" placeholder="Batch #" />
                    </td>
                    <td>
                      <button class="btn-icon text-danger" (click)="removeLineItem(i)" [disabled]="deliveryItems.length === 1">×</button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-ghost" (click)="closeModal()" [disabled]="isSaving">Cancel</button>
            <button class="btn btn-primary" (click)="saveDelivery()" [disabled]="isSaving" id="btn-save-dn">
              {{ isSaving ? 'Saving...' : 'Create Delivery Challan' }}
            </button>
          </div>
        </div>
      </div>

      <!-- View Details Modal -->
      <div *ngIf="selectedDelivery" class="modal-backdrop">
        <div class="glass-panel modal-card modal-lg">
          <div class="modal-header">
            <h3>Challan Details - {{ selectedDelivery.deliveryNumber }}</h3>
            <button class="close-btn" (click)="selectedDelivery = null">×</button>
          </div>

          <div class="modal-body">
            <div style="display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; margin-bottom: 20px;">
              <div><strong>Customer:</strong> {{ selectedDelivery.customerName }}</div>
              <div><strong>Origin Godown:</strong> {{ selectedDelivery.warehouseName }}</div>
              <div><strong>Delivery Date:</strong> {{ selectedDelivery.deliveryDate | date:'mediumDate' }}</div>
              <div><strong>Status:</strong> <span class="badge" [ngClass]="getStatusClass(selectedDelivery.status)">{{ selectedDelivery.statusName }}</span></div>
              <div *ngIf="selectedDelivery.vehicleNumber"><strong>Vehicle:</strong> {{ selectedDelivery.vehicleNumber }}</div>
              <div *ngIf="selectedDelivery.transporterName"><strong>Transporter:</strong> {{ selectedDelivery.transporterName }}</div>
              <div *ngIf="selectedDelivery.dispatchedBy"><strong>Dispatched By:</strong> {{ selectedDelivery.dispatchedBy }}</div>
              <div *ngIf="selectedDelivery.dispatchedAt"><strong>Dispatched At:</strong> {{ selectedDelivery.dispatchedAt | date:'short' }}</div>
            </div>

            <h4>Dispatched Items</h4>
            <table class="data-table compact-table">
              <thead>
                <tr>
                  <th>Product</th>
                  <th>Quantity</th>
                  <th>Unit</th>
                  <th>Bags / Secondary</th>
                  <th>Batch Number</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let item of selectedDelivery.items">
                  <td>{{ item.productName }} ({{ item.productCode }})</td>
                  <td><strong>{{ item.dispatchedQty | number:'1.2-2' }}</strong></td>
                  <td>{{ item.unitCode }}</td>
                  <td>{{ item.secondaryQty ? (item.secondaryQty + ' ' + (item.secondaryUnitCode || 'BAG')) : '-' }}</td>
                  <td>{{ item.batchNumber || '-' }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="selectedDelivery = null">Close</button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class DeliveriesComponent implements OnInit {
  private readonly salesService = inject(SalesService);
  private readonly masterDataService = inject(MasterDataService);

  readonly deliveries = signal<DeliveryNote[]>([]);
  readonly customers = signal<Party[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly products = signal<Product[]>([]);
  readonly customerOrders = signal<SalesOrder[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  statusFilter: DeliveryStatus | null = null;
  customerFilter: string | null = null;
  warehouseFilter: string | null = null;

  isModalOpen = signal(false);
  isSaving = false;
  selectedDelivery: DeliveryNote | null = null;

  newDelivery: any = {
    branchId: '',
    warehouseId: '',
    customerId: '',
    deliveryDate: new Date().toISOString().substring(0, 10),
    salesOrderId: null,
    vehicleNumber: '',
    transporterName: '',
    notes: ''
  };

  deliveryItems: DeliveryItemForm[] = [];

  ngOnInit(): void {
    this.loadDropdowns();
    this.loadDeliveries();
  }

  loadDeliveries(): void {
    this.isLoading.set(true);
    this.salesService.getDeliveries(
      this.customerFilter || undefined,
      this.warehouseFilter || undefined,
      this.statusFilter || undefined
    ).subscribe({
      next: res => {
        this.deliveries.set(res.data || []);
        this.isLoading.set(false);
      },
      error: err => {
        this.errorMessage.set(err?.error?.message || 'Failed to load deliveries');
        this.isLoading.set(false);
      }
    });
  }

  loadDropdowns(): void {
    this.masterDataService.getParties(undefined, 1).subscribe(res => {
      this.customers.set(res.data || []);
    });
    this.masterDataService.getBranches().subscribe(res => {
      this.branches.set(res.data || []);
    });
    this.masterDataService.getWarehouses().subscribe(res => {
      this.warehouses.set(res.data || []);
    });
    this.masterDataService.getProducts().subscribe(res => {
      this.products.set(res.data || []);
    });
  }

  filteredWarehouses(): Warehouse[] {
    if (!this.newDelivery.branchId) return this.warehouses();
    return this.warehouses().filter(w => w.branchId === this.newDelivery.branchId);
  }

  onBranchChanged(): void {
    const list = this.filteredWarehouses();
    this.newDelivery.warehouseId = list.length > 0 ? list[0].id : '';
  }

  onCustomerChanged(): void {
    if (!this.newDelivery.customerId) {
      this.customerOrders.set([]);
      return;
    }
    this.salesService.getOrders(this.newDelivery.customerId).subscribe({
      next: res => {
        const eligible = (res.data || []).filter(o => o.status === 2 || o.status === 3);
        this.customerOrders.set(eligible);
      }
    });
  }

  onSalesOrderSelected(): void {
    if (!this.newDelivery.salesOrderId) return;
    const so = this.customerOrders().find(o => o.id === this.newDelivery.salesOrderId);
    if (so && so.items.length > 0) {
      this.deliveryItems = so.items.map(i => ({
        productId: i.productId,
        dispatchedQty: Math.max(0, i.orderedQty - i.deliveredQty),
        unitCode: i.unitCode,
        secondaryQty: i.secondaryQty,
        secondaryUnitCode: i.secondaryUnitCode,
        batchNumber: ''
      }));
    }
  }

  openCreateModal(): void {
    const bId = this.branches().length > 0 ? this.branches()[0].id : '';
    this.newDelivery = {
      branchId: bId,
      warehouseId: '',
      customerId: this.customers().length > 0 ? this.customers()[0].id : '',
      deliveryDate: new Date().toISOString().substring(0, 10),
      salesOrderId: null,
      vehicleNumber: '',
      transporterName: '',
      notes: ''
    };
    this.onBranchChanged();
    this.onCustomerChanged();
    this.deliveryItems = [];
    this.addLineItem();
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  addLineItem(): void {
    const firstProd = this.products().length > 0 ? this.products()[0] : null;
    this.deliveryItems.push({
      productId: firstProd?.id || '',
      dispatchedQty: 100,
      unitCode: firstProd?.baseUnitCode || 'KG',
      secondaryQty: firstProd?.conversionFactor ? Math.round(100 / firstProd.conversionFactor) : undefined,
      secondaryUnitCode: firstProd?.secondaryUnitCode,
      batchNumber: ''
    });
  }

  removeLineItem(index: number): void {
    this.deliveryItems.splice(index, 1);
  }

  onProductSelected(item: DeliveryItemForm): void {
    const prod = this.products().find(p => p.id === item.productId);
    if (prod) {
      item.unitCode = prod.baseUnitCode;
      item.secondaryUnitCode = prod.secondaryUnitCode;
      if (prod.conversionFactor && item.dispatchedQty) {
        item.secondaryQty = Math.round(item.dispatchedQty / prod.conversionFactor);
      }
    }
  }

  saveDelivery(): void {
    if (!this.newDelivery.branchId || !this.newDelivery.warehouseId || !this.newDelivery.customerId || this.deliveryItems.length === 0) {
      this.errorMessage.set('Please select branch, origin warehouse, customer and add items.');
      return;
    }

    this.isSaving = true;
    const req: CreateDeliveryNoteRequest = {
      branchId: this.newDelivery.branchId,
      warehouseId: this.newDelivery.warehouseId,
      customerId: this.newDelivery.customerId,
      deliveryDate: new Date(this.newDelivery.deliveryDate).toISOString(),
      salesOrderId: this.newDelivery.salesOrderId || undefined,
      vehicleNumber: this.newDelivery.vehicleNumber,
      transporterName: this.newDelivery.transporterName,
      notes: this.newDelivery.notes,
      items: this.deliveryItems.map(i => ({
        productId: i.productId,
        dispatchedQty: i.dispatchedQty,
        unitCode: i.unitCode,
        secondaryQty: i.secondaryQty,
        secondaryUnitCode: i.secondaryUnitCode,
        batchNumber: i.batchNumber
      }))
    };

    this.salesService.createDelivery(req).subscribe({
      next: () => {
        this.isSaving = false;
        this.isModalOpen.set(false);
        this.successMessage.set('Delivery note created successfully.');
        this.loadDeliveries();
      },
      error: err => {
        this.isSaving = false;
        this.errorMessage.set(err?.error?.message || 'Failed to save delivery note');
      }
    });
  }

  dispatchDelivery(dn: DeliveryNote): void {
    if (!confirm(`Are you sure you want to dispatch challan ${dn.deliveryNumber}? This will atomically issue stock from warehouse.`)) {
      return;
    }

    this.salesService.dispatchDelivery(dn.id).subscribe({
      next: () => {
        this.successMessage.set(`Challan ${dn.deliveryNumber} dispatched and stock issued successfully.`);
        this.loadDeliveries();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Dispatch failed')
    });
  }

  cancelDelivery(dn: DeliveryNote): void {
    if (!confirm(`Cancel delivery note ${dn.deliveryNumber}?`)) return;

    this.salesService.cancelDelivery(dn.id).subscribe({
      next: () => {
        this.successMessage.set(`Challan ${dn.deliveryNumber} cancelled.`);
        this.loadDeliveries();
      },
      error: err => this.errorMessage.set(err?.error?.message || 'Cancel failed')
    });
  }

  viewDetails(dn: DeliveryNote): void {
    this.selectedDelivery = dn;
  }

  getStatusClass(status: number): string {
    switch (status) {
      case 1: return 'status-draft';
      case 2: return 'status-received'; // Dispatched
      case 3: return 'status-cancelled'; // Cancelled
      default: return 'status-draft';
    }
  }
}
