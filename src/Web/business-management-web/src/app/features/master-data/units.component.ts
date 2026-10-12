import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { UnitOfMeasure, CreateUnitRequest } from '../../core/models/master-data.models';

@Component({
  selector: 'app-units',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Units of Measure (UoM)</h1>
          <p class="page-subtitle">Standard measurement units for inventory, packaging, dual-unit conversion, and invoicing</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canManage()" class="btn btn-primary" (click)="openCreateModal()" id="btn-add-unit">
            <span>+ Add Unit</span>
          </button>
        </div>
      </div>

      <div class="glass-panel content-panel">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading units...</p>
        </div>

        <div *ngIf="!isLoading()" class="units-grid">
          <div *ngFor="let u of units()" class="unit-card glass-panel" [class.base-card]="u.isBaseUnit">
            <div class="unit-card-header">
              <span class="unit-code font-mono font-bold">{{ u.code }}</span>
              <span *ngIf="u.isBaseUnit" class="badge badge-primary">Primary Base Unit</span>
            </div>
            <div class="unit-card-body">
              <h3 class="unit-name">{{ u.name }}</h3>
              <p class="unit-symbol font-mono">Symbol: {{ u.symbol }}</p>
            </div>
            <div class="unit-card-footer">
              <span class="badge" [ngClass]="u.isActive ? 'badge-success' : 'badge-danger'">
                {{ u.isActive ? 'Active' : 'Inactive' }}
              </span>
              <button *ngIf="canManage()" class="btn-icon" (click)="toggleStatus(u)" [title]="u.isActive ? 'Deactivate' : 'Activate'">
                {{ u.isActive ? '🚫' : '✅' }}
              </button>
            </div>
          </div>
        </div>
      </div>

      <!-- Create Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2 class="modal-title">Create Unit of Measure</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveUnit()">
            <div class="modal-body">
              <div class="form-group">
                <label class="form-label">Unit Code (Standard) *</label>
                <input type="text" class="form-control font-mono" placeholder="e.g. KG, MT, BAG, PCS" [(ngModel)]="formCode" name="formCode" required />
              </div>

              <div class="form-group">
                <label class="form-label">Unit Name *</label>
                <input type="text" class="form-control" placeholder="e.g. Kilogram, Metric Ton, Bag" [(ngModel)]="formName" name="formName" required />
              </div>

              <div class="form-group">
                <label class="form-label">Symbol *</label>
                <input type="text" class="form-control font-mono" placeholder="e.g. kg, mt, bag" [(ngModel)]="formSymbol" name="formSymbol" required />
              </div>

              <div class="form-group checkbox-group">
                <label class="checkbox-label">
                  <input type="checkbox" [(ngModel)]="formIsBaseUnit" name="formIsBaseUnit" />
                  <span>Is Standard Base Unit (e.g. KG)</span>
                </label>
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-outline" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSubmitting()">
                {{ isSubmitting() ? 'Saving...' : 'Save Unit' }}
              </button>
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

    .content-panel {
      padding: 24px;
    }

    .units-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(240px, 1fr));
      gap: 16px;
    }

    .unit-card {
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 12px;
      border: 1px solid var(--border-color);
      transition: var(--transition);
    }

    .unit-card:hover {
      transform: translateY(-2px);
      border-color: rgba(99, 102, 241, 0.4);
    }

    .base-card {
      border-color: rgba(99, 102, 241, 0.3);
      background: linear-gradient(135deg, rgba(99, 102, 241, 0.08), rgba(17, 24, 39, 0.8));
    }

    .unit-card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .unit-code {
      font-size: 1.25rem;
      color: #ffffff;
    }

    .unit-name {
      font-size: 1rem;
      font-weight: 600;
      margin: 0 0 4px 0;
    }

    .unit-symbol {
      font-size: 0.8125rem;
      color: var(--text-dim);
      margin: 0;
    }

    .unit-card-footer {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-top: auto;
      padding-top: 12px;
      border-top: 1px solid rgba(255, 255, 255, 0.05);
    }

    .btn-icon {
      background: transparent;
      border: 1px solid var(--border-color);
      border-radius: var(--radius-sm);
      padding: 6px;
      cursor: pointer;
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
      max-width: 480px;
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

    .checkbox-label {
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 0.875rem;
      cursor: pointer;
    }

    .modal-footer {
      padding: 16px 24px;
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      border-top: 1px solid var(--border-color);
    }

    .loading-state {
      padding: 40px;
      text-align: center;
      color: var(--text-dim);
    }
  `]
})
export class UnitsComponent implements OnInit {
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly units = signal<UnitOfMeasure[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly isModalOpen = signal<boolean>(false);

  formCode: string = '';
  formName: string = '';
  formSymbol: string = '';
  formIsBaseUnit: boolean = false;

  readonly canManage = () => this.authService.hasPermission('UOM_MANAGE');

  ngOnInit(): void {
    this.loadUnits();
  }

  loadUnits(): void {
    this.isLoading.set(true);
    this.masterDataService.getUnits().subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success) this.units.set(res.data);
      },
      error: () => this.isLoading.set(false)
    });
  }

  openCreateModal(): void {
    this.formCode = '';
    this.formName = '';
    this.formSymbol = '';
    this.formIsBaseUnit = false;
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  saveUnit(): void {
    this.isSubmitting.set(true);
    const req: CreateUnitRequest = {
      code: this.formCode,
      name: this.formName,
      symbol: this.formSymbol,
      isBaseUnit: this.formIsBaseUnit
    };

    this.masterDataService.createUnit(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeModal();
          this.loadUnits();
        } else {
          alert(res.errors[0]?.message || 'Failed to create unit');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        alert(err.error?.errors?.[0]?.message || 'Failed to create unit');
      }
    });
  }

  toggleStatus(u: UnitOfMeasure): void {
    this.masterDataService.toggleUnitStatus(u.id, !u.isActive).subscribe({
      next: res => {
        if (res.success) this.loadUnits();
      }
    });
  }
}
