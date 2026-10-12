import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { Branch, Warehouse, CreateBranchRequest, CreateWarehouseRequest } from '../../core/models/master-data.models';

@Component({
  selector: 'app-locations',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Branches & Warehouses</h1>
          <p class="page-subtitle">Operating branches, physical godowns, and inventory storage depots</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canManageBranch()" class="btn btn-outline" (click)="openCreateBranchModal()" id="btn-add-branch">
            + Add Branch
          </button>
          <button *ngIf="canManageWarehouse()" class="btn btn-primary" (click)="openCreateWarehouseModal()" id="btn-add-warehouse">
            + Add Warehouse
          </button>
        </div>
      </div>

      <div class="glass-panel content-panel">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading locations...</p>
        </div>

        <div *ngIf="!isLoading()" class="branches-list">
          <div *ngFor="let b of branches()" class="branch-card glass-panel">
            <div class="branch-card-header">
              <div class="branch-title-group">
                <span class="branch-icon">🏢</span>
                <div>
                  <h3 class="branch-name">{{ b.name }}</h3>
                  <span class="branch-code font-mono text-dim">Code: {{ b.code }}</span>
                </div>
              </div>
              <div class="branch-meta">
                <span *ngIf="b.gstNumber" class="gstin-badge font-mono">GST: {{ b.gstNumber }}</span>
                <span *ngIf="b.state" class="state-badge">{{ b.state }} ({{ b.stateCode }})</span>
                <span class="badge" [ngClass]="b.isActive ? 'badge-success' : 'badge-danger'">
                  {{ b.isActive ? 'Active' : 'Inactive' }}
                </span>
              </div>
            </div>

            <!-- Warehouses inside this branch -->
            <div class="warehouses-subpanel">
              <h4 class="subpanel-title">Attached Warehouses ({{ getBranchWarehouses(b.id).length }})</h4>
              <div class="warehouses-grid">
                <div *ngFor="let wh of getBranchWarehouses(b.id)" class="wh-item">
                  <div class="wh-header">
                    <span class="wh-icon">📦</span>
                    <span class="wh-name font-bold">{{ wh.name }}</span>
                    <span class="wh-code font-mono text-dim">({{ wh.code }})</span>
                  </div>
                  <p *ngIf="wh.address" class="wh-addr">{{ wh.address }}</p>
                </div>

                <div *ngIf="getBranchWarehouses(b.id).length === 0" class="empty-wh">
                  <span>No warehouses configured for this branch yet.</span>
                </div>
              </div>
            </div>
          </div>

          <div *ngIf="branches().length === 0" class="empty-state">
            <p>No branches found. Onboard your primary operational branch.</p>
          </div>
        </div>
      </div>

      <!-- Add Branch Modal -->
      <div *ngIf="isBranchModalOpen()" class="modal-backdrop" (click)="closeBranchModal()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2 class="modal-title">Create Operating Branch</h2>
            <button class="close-btn" (click)="closeBranchModal()">✕</button>
          </div>

          <form (ngSubmit)="saveBranch()">
            <div class="modal-body">
              <div class="form-group">
                <label class="form-label">Branch Code *</label>
                <input type="text" class="form-control font-mono" placeholder="e.g. BR-HQ, BR-BHIWANDI" [(ngModel)]="branchCode" name="branchCode" required />
              </div>
              <div class="form-group">
                <label class="form-label">Branch Name *</label>
                <input type="text" class="form-control" placeholder="e.g. Bhiwandi Central Depot" [(ngModel)]="branchName" name="branchName" required />
              </div>
              <div class="form-group">
                <label class="form-label">Branch GSTIN</label>
                <input type="text" class="form-control font-mono" placeholder="15-character GSTIN" [(ngModel)]="branchGst" name="branchGst" maxlength="15" />
              </div>
              <div class="form-group">
                <label class="form-label">City</label>
                <input type="text" class="form-control" placeholder="e.g. Bhiwandi, Thane" [(ngModel)]="branchCity" name="branchCity" />
              </div>
              <div class="form-group">
                <label class="form-label">State</label>
                <input type="text" class="form-control" placeholder="e.g. Maharashtra" [(ngModel)]="branchState" name="branchState" />
              </div>
              <div class="form-group">
                <label class="form-label">State Code (2 digits)</label>
                <input type="text" class="form-control font-mono" placeholder="27" [(ngModel)]="branchStateCode" name="branchStateCode" maxlength="2" />
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-outline" (click)="closeBranchModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSubmitting()">Create Branch</button>
            </div>
          </form>
        </div>
      </div>

      <!-- Add Warehouse Modal -->
      <div *ngIf="isWarehouseModalOpen()" class="modal-backdrop" (click)="closeWarehouseModal()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2 class="modal-title">Create Warehouse Location</h2>
            <button class="close-btn" (click)="closeWarehouseModal()">✕</button>
          </div>

          <form (ngSubmit)="saveWarehouse()">
            <div class="modal-body">
              <div class="form-group">
                <label class="form-label">Parent Branch *</label>
                <select class="form-control" [(ngModel)]="whBranchId" name="whBranchId" required>
                  <option *ngFor="let b of branches()" [value]="b.id">{{ b.name }} ({{ b.code }})</option>
                </select>
              </div>
              <div class="form-group">
                <label class="form-label">Warehouse Code *</label>
                <input type="text" class="form-control font-mono" placeholder="e.g. WH-A1, GODOWN-01" [(ngModel)]="whCode" name="whCode" required />
              </div>
              <div class="form-group">
                <label class="form-label">Warehouse Name *</label>
                <input type="text" class="form-control" placeholder="e.g. Godown Gala 101" [(ngModel)]="whName" name="whName" required />
              </div>
              <div class="form-group">
                <label class="form-label">Physical Address</label>
                <textarea class="form-control" rows="2" placeholder="Compound name, gala number, road" [(ngModel)]="whAddress" name="whAddress"></textarea>
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-outline" (click)="closeWarehouseModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSubmitting()">Create Warehouse</button>
            </div>
          </form>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      display: flex;
      flex-direction: column;
      gap: 24px;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .page-title {
      font-size: 1.75rem;
      font-weight: 800;
      color: #ffffff;
      margin: 0;
    }

    .page-subtitle {
      color: var(--text-muted);
      margin: 4px 0 0 0;
      font-size: 0.875rem;
    }

    .header-actions {
      display: flex;
      gap: 12px;
    }

    .content-panel {
      padding: 24px;
    }

    .branches-list {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .branch-card {
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 16px;
      border: 1px solid var(--border-color);
    }

    .branch-card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 12px;
    }

    .branch-title-group {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .branch-icon {
      font-size: 1.75rem;
    }

    .branch-name {
      font-size: 1.125rem;
      font-weight: 700;
      margin: 0;
      color: #ffffff;
    }

    .branch-meta {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .gstin-badge, .state-badge {
      font-size: 0.75rem;
      padding: 3px 8px;
      background: rgba(255, 255, 255, 0.05);
      border-radius: 4px;
      color: var(--text-dim);
    }

    .warehouses-subpanel {
      background: rgba(0, 0, 0, 0.2);
      border-radius: var(--radius-md);
      padding: 16px;
    }

    .subpanel-title {
      font-size: 0.8125rem;
      font-weight: 700;
      color: var(--text-dim);
      text-transform: uppercase;
      margin: 0 0 12px 0;
      letter-spacing: 0.05em;
    }

    .warehouses-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(240px, 1fr));
      gap: 12px;
    }

    .wh-item {
      padding: 12px;
      border-radius: var(--radius-sm);
      background: rgba(255, 255, 255, 0.03);
      border: 1px solid rgba(255, 255, 255, 0.05);
    }

    .wh-header {
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .wh-addr {
      margin: 6px 0 0 0;
      font-size: 0.75rem;
      color: var(--text-dim);
    }

    .empty-wh {
      color: var(--text-dim);
      font-size: 0.8125rem;
      font-style: italic;
    }

    /* Modal */
    .modal-backdrop {
      position: fixed;
      top: 0;
      left: 0;
      width: 100vw;
      height: 100vh;
      background: rgba(0, 0, 0, 0.75);
      backdrop-filter: blur(8px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
    }

    .modal-card {
      background: #111827;
      border: 1px solid var(--border-color);
      border-radius: var(--radius-lg);
      width: 90%;
      max-width: 500px;
    }

    .modal-header {
      padding: 20px 24px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid var(--border-color);
    }

    .modal-title {
      font-size: 1.25rem;
      font-weight: 700;
      margin: 0;
    }

    .close-btn {
      background: transparent;
      border: none;
      color: var(--text-dim);
      font-size: 1.25rem;
      cursor: pointer;
    }

    .modal-body {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 16px;
    }

    .modal-footer {
      padding: 16px 24px;
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      border-top: 1px solid var(--border-color);
    }

    .loading-state, .empty-state {
      padding: 40px;
      text-align: center;
      color: var(--text-dim);
    }
  `]
})
export class LocationsComponent implements OnInit {
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly branches = signal<Branch[]>([]);
  readonly warehouses = signal<Warehouse[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly isBranchModalOpen = signal<boolean>(false);
  readonly isWarehouseModalOpen = signal<boolean>(false);

  // Branch form
  branchCode: string = '';
  branchName: string = '';
  branchGst: string = '';
  branchCity: string = '';
  branchState: string = '';
  branchStateCode: string = '';

  // Warehouse form
  whBranchId: string = '';
  whCode: string = '';
  whName: string = '';
  whAddress: string = '';

  readonly canManageBranch = () => this.authService.hasPermission('BRANCH_MANAGE');
  readonly canManageWarehouse = () => this.authService.hasPermission('WAREHOUSE_MANAGE');

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);
    this.masterDataService.getBranches().subscribe({
      next: res => {
        if (res.success) {
          this.branches.set(res.data);
          if (res.data.length > 0) this.whBranchId = res.data[0].id;
        }
      }
    });

    this.masterDataService.getWarehouses().subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success) this.warehouses.set(res.data);
      },
      error: () => this.isLoading.set(false)
    });
  }

  getBranchWarehouses(branchId: string): Warehouse[] {
    return this.warehouses().filter(w => w.branchId === branchId);
  }

  openCreateBranchModal(): void {
    this.branchCode = '';
    this.branchName = '';
    this.branchGst = '';
    this.branchCity = '';
    this.branchState = '';
    this.branchStateCode = '';
    this.isBranchModalOpen.set(true);
  }

  closeBranchModal(): void {
    this.isBranchModalOpen.set(false);
  }

  saveBranch(): void {
    this.isSubmitting.set(true);
    const req: CreateBranchRequest = {
      code: this.branchCode,
      name: this.branchName,
      gstNumber: this.branchGst || undefined,
      city: this.branchCity || undefined,
      state: this.branchState || undefined,
      stateCode: this.branchStateCode || undefined,
      country: 'IND'
    };

    this.masterDataService.createBranch(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeBranchModal();
          this.loadData();
        } else {
          alert(res.errors[0]?.message || 'Failed to create branch');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        alert(err.error?.errors?.[0]?.message || 'Creation failed');
      }
    });
  }

  openCreateWarehouseModal(): void {
    this.whCode = '';
    this.whName = '';
    this.whAddress = '';
    if (this.branches().length > 0 && !this.whBranchId) {
      this.whBranchId = this.branches()[0].id;
    }
    this.isWarehouseModalOpen.set(true);
  }

  closeWarehouseModal(): void {
    this.isWarehouseModalOpen.set(false);
  }

  saveWarehouse(): void {
    this.isSubmitting.set(true);
    const req: CreateWarehouseRequest = {
      branchId: this.whBranchId,
      code: this.whCode,
      name: this.whName,
      address: this.whAddress || undefined
    };

    this.masterDataService.createWarehouse(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeWarehouseModal();
          this.loadData();
        } else {
          alert(res.errors[0]?.message || 'Failed to create warehouse');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        alert(err.error?.errors?.[0]?.message || 'Creation failed');
      }
    });
  }
}
