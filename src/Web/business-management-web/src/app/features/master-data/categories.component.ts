import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { Category, CategoryTree, CreateCategoryRequest } from '../../core/models/master-data.models';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Product Categories</h1>
          <p class="page-subtitle">Organize polymers and materials into multi-level classification trees</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canManage()" class="btn btn-primary" (click)="openCreateModal()" id="btn-add-category">
            <span>+ Add Category</span>
          </button>
        </div>
      </div>

      <div class="view-grid">
        <!-- Tree View Panel -->
        <div class="glass-panel tree-panel">
          <h3 class="panel-title">Hierarchy Tree</h3>
          <div *ngIf="isLoading()" class="loading-state">
            <div class="spinner"></div>
            <p>Loading tree...</p>
          </div>

          <div *ngIf="!isLoading()" class="tree-container">
            <div *ngFor="let node of categoryTree()" class="tree-node">
              <div class="tree-node-content">
                <span class="node-icon">📁</span>
                <span class="node-name font-bold">{{ node.name }}</span>
                <span class="node-code font-mono text-dim">({{ node.code }})</span>
              </div>

              <!-- Children -->
              <div *ngIf="node.children && node.children.length > 0" class="tree-children">
                <div *ngFor="let child of node.children" class="tree-child-node">
                  <span class="node-branch">└──</span>
                  <span class="node-icon">📄</span>
                  <span class="node-name">{{ child.name }}</span>
                  <span class="node-code font-mono text-dim">({{ child.code }})</span>
                </div>
              </div>
            </div>

            <div *ngIf="categoryTree().length === 0" class="empty-state">
              <p>No categories defined yet.</p>
            </div>
          </div>
        </div>

        <!-- Flat Table Panel -->
        <div class="glass-panel table-panel">
          <h3 class="panel-title">All Categories</h3>
          <table class="data-table">
            <thead>
              <tr>
                <th>Code</th>
                <th>Name</th>
                <th>Parent</th>
                <th>Subcategories</th>
                <th>Products</th>
                <th>Status</th>
                <th *ngIf="canManage()">Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let c of flatCategories()">
                <td class="font-mono font-bold text-accent">{{ c.code }}</td>
                <td class="font-bold">{{ c.name }}</td>
                <td><span class="parent-tag">{{ c.parentName || 'Top Level' }}</span></td>
                <td><span class="badge badge-secondary">{{ c.subCategoryCount }} sub</span></td>
                <td><span class="badge badge-primary">{{ c.productCount }} items</span></td>
                <td>
                  <span class="badge" [ngClass]="c.isActive ? 'badge-success' : 'badge-danger'">
                    {{ c.isActive ? 'Active' : 'Inactive' }}
                  </span>
                </td>
                <td *ngIf="canManage()">
                  <button class="btn-icon" (click)="toggleStatus(c)" [title]="c.isActive ? 'Deactivate' : 'Activate'">
                    {{ c.isActive ? '🚫' : '✅' }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Create Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-card" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2 class="modal-title">Create Product Category</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveCategory()">
            <div class="modal-body">
              <div class="form-group">
                <label class="form-label">Category Code *</label>
                <input type="text" class="form-control font-mono" placeholder="e.g. PP, HDPE" [(ngModel)]="formCode" name="formCode" required />
              </div>

              <div class="form-group">
                <label class="form-label">Category Name *</label>
                <input type="text" class="form-control" placeholder="e.g. Polypropylene" [(ngModel)]="formName" name="formName" required />
              </div>

              <div class="form-group">
                <label class="form-label">Parent Category (Optional)</label>
                <select class="form-control" [(ngModel)]="formParentId" name="formParentId">
                  <option [ngValue]="null">None (Top Level Root)</option>
                  <option *ngFor="let c of flatCategories()" [ngValue]="c.id">{{ c.name }} ({{ c.code }})</option>
                </select>
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-outline" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSubmitting()">
                {{ isSubmitting() ? 'Saving...' : 'Create Category' }}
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

    .view-grid {
      display: grid;
      grid-template-columns: 320px 1fr;
      gap: 24px;
    }

    @media (max-width: 900px) {
      .view-grid {
        grid-template-columns: 1fr;
      }
    }

    .panel-title {
      font-size: 1rem;
      font-weight: 700;
      margin-bottom: 16px;
      color: #ffffff;
    }

    .tree-panel {
      padding: 20px;
      height: fit-content;
    }

    .tree-container {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }

    .tree-node-content {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 6px 10px;
      border-radius: var(--radius-sm);
      background: rgba(255, 255, 255, 0.03);
    }

    .tree-children {
      margin-left: 20px;
      margin-top: 6px;
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .tree-child-node {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 4px 8px;
      font-size: 0.8125rem;
    }

    .node-branch {
      color: var(--text-dim);
    }

    .parent-tag {
      font-size: 0.75rem;
      padding: 2px 6px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.05);
      color: var(--text-muted);
    }

    .table-panel {
      padding: 0;
      overflow-x: auto;
    }

    .table-panel .panel-title {
      padding: 20px 20px 0 20px;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
    }

    .data-table th {
      padding: 14px 16px;
      background: rgba(255, 255, 255, 0.02);
      border-bottom: 1px solid var(--border-color);
      color: var(--text-dim);
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .data-table td {
      padding: 14px 16px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.04);
      font-size: 0.875rem;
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
      padding: 30px 10px;
      text-align: center;
      color: var(--text-dim);
    }
  `]
})
export class CategoriesComponent implements OnInit {
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly categoryTree = signal<CategoryTree[]>([]);
  readonly flatCategories = signal<Category[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly isModalOpen = signal<boolean>(false);

  formCode: string = '';
  formName: string = '';
  formParentId: string | null = null;

  readonly canManage = () => this.authService.hasPermission('CATEGORY_MANAGE');

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading.set(true);
    this.masterDataService.getCategoriesTree().subscribe({
      next: res => {
        if (res.success) this.categoryTree.set(res.data);
      }
    });

    this.masterDataService.getCategories(1, 100).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success) this.flatCategories.set(res.data);
      },
      error: () => this.isLoading.set(false)
    });
  }

  openCreateModal(): void {
    this.formCode = '';
    this.formName = '';
    this.formParentId = null;
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  saveCategory(): void {
    this.isSubmitting.set(true);
    const req: CreateCategoryRequest = {
      code: this.formCode,
      name: this.formName,
      parentId: this.formParentId || undefined
    };

    this.masterDataService.createCategory(req).subscribe({
      next: res => {
        this.isSubmitting.set(false);
        if (res.success) {
          this.closeModal();
          this.loadData();
        } else {
          alert(res.errors[0]?.message || 'Failed to create category');
        }
      },
      error: err => {
        this.isSubmitting.set(false);
        alert(err.error?.errors?.[0]?.message || 'Creation failed');
      }
    });
  }

  toggleStatus(c: Category): void {
    this.masterDataService.toggleCategoryStatus(c.id, !c.isActive).subscribe({
      next: res => {
        if (res.success) this.loadData();
      }
    });
  }
}
