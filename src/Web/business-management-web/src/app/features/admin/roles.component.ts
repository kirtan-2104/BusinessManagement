import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RoleService } from '../../core/services/role.service';
import { Role, Permission } from '../../core/models/auth.models';

@Component({
  selector: 'app-roles',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="admin-page">
      <div class="page-header">
        <div>
          <h1 class="page-title">Roles & Access Control (RBAC)</h1>
          <p class="page-subtitle">Configure security roles and granular permission sets</p>
        </div>
        <button id="add-role-btn" type="button" class="btn btn-primary" (click)="openCreateModal()">
          + Create Custom Role
        </button>
      </div>

      @if (errorMessage()) {
        <div class="alert alert-danger" id="role-error-alert">
          <span>{{ errorMessage() }}</span>
        </div>
      }

      <div class="roles-grid">
        @for (role of roles(); track role.id) {
          <div class="role-card glass-panel" [id]="'role-card-' + role.id">
            <div class="role-header">
              <div class="role-title-row">
                <h3 class="role-name">{{ role.name }}</h3>
                @if (role.isSystemRole) {
                  <span class="badge badge-secondary">System Role</span>
                }
              </div>
              <p class="role-desc">{{ role.description || 'No description provided.' }}</p>
            </div>

            <div class="role-body">
              <span class="permissions-count">
                {{ role.permissions.length }} Granted Permission(s)
              </span>
              <div class="permissions-list">
                @for (perm of role.permissions; track perm) {
                  <span class="badge badge-primary">{{ perm }}</span>
                } @empty {
                  <span class="text-dim">No permissions assigned.</span>
                }
              </div>
            </div>
          </div>
        }
      </div>

      <!-- Create Role Modal -->
      @if (showModal()) {
        <div class="modal-backdrop" (click)="closeModal()">
          <div class="modal-dialog modal-lg glass-panel" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2 class="modal-title">Create Custom Role</h2>
              <button type="button" class="btn-close" (click)="closeModal()">✕</button>
            </div>

            <form (ngSubmit)="onCreateRole()" class="modal-body">
              <div class="form-group">
                <label class="form-label" for="role-name-input">Role Name</label>
                <input
                  id="role-name-input"
                  type="text"
                  class="form-input"
                  [(ngModel)]="newRoleName"
                  name="newRoleName"
                  required
                  placeholder="e.g. WarehouseSupervisor"
                />
              </div>

              <div class="form-group">
                <label class="form-label" for="role-desc-input">Description</label>
                <input
                  id="role-desc-input"
                  type="text"
                  class="form-input"
                  [(ngModel)]="newRoleDescription"
                  name="newRoleDescription"
                  placeholder="Operational responsibilities and scope"
                />
              </div>

              <div class="form-group">
                <label class="form-label">Assign Granular Permissions</label>
                
                <div class="modules-accordion">
                  @for (module of getModules(); track module) {
                    <div class="module-block">
                      <div class="module-title">{{ module }}</div>
                      <div class="permissions-checklist">
                        @for (perm of getPermissionsForModule(module); track perm.id) {
                          <label class="perm-checkbox-item">
                            <input
                              type="checkbox"
                              [checked]="isPermissionSelected(perm.code)"
                              (change)="togglePermission(perm.code)"
                            />
                            <div>
                              <strong class="perm-code">{{ perm.code }}</strong>
                              <span class="perm-desc">{{ perm.description }}</span>
                            </div>
                          </label>
                        }
                      </div>
                    </div>
                  }
                </div>
              </div>

              <div class="modal-footer">
                <button type="button" class="btn btn-secondary" (click)="closeModal()">Cancel</button>
                <button
                  id="save-role-btn"
                  type="submit"
                  class="btn btn-primary"
                  [disabled]="isSaving() || !newRoleName || selectedPermissions.length === 0"
                >
                  {{ isSaving() ? 'Saving...' : 'Create Role' }}
                </button>
              </div>
            </form>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .admin-page {
      padding: 32px;
      display: flex;
      flex-direction: column;
      gap: 24px;
    }

    .page-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .page-title {
      font-size: 1.5rem;
      font-weight: 800;
      color: var(--text-main);
    }

    .page-subtitle {
      font-size: 0.875rem;
      color: var(--text-muted);
      margin-top: 4px;
    }

    .roles-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(360px, 1fr));
      gap: 20px;
    }

    .role-card {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 16px;
    }

    .role-title-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 6px;
    }

    .role-name {
      font-size: 1.125rem;
      font-weight: 700;
      color: var(--text-main);
    }

    .role-desc {
      font-size: 0.8125rem;
      color: var(--text-muted);
    }

    .permissions-count {
      display: block;
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-dim);
      margin-bottom: 8px;
    }

    .permissions-list {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
      max-height: 180px;
      overflow-y: auto;
    }

    .modal-backdrop {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      background: rgba(0, 0, 0, 0.75);
      backdrop-filter: blur(8px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 100;
      padding: 20px;
    }

    .modal-dialog {
      width: 100%;
      background: var(--bg-surface);
      border: 1px solid rgba(255, 255, 255, 0.15);
      border-radius: var(--radius-lg);
      overflow: hidden;
      max-height: 90vh;
      display: flex;
      flex-direction: column;
    }

    .modal-lg {
      max-width: 680px;
    }

    .modal-header {
      padding: 20px 24px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      border-bottom: 1px solid var(--border-color);
    }

    .modal-title {
      font-size: 1.125rem;
      font-weight: 700;
    }

    .btn-close {
      background: transparent;
      border: none;
      color: var(--text-muted);
      font-size: 1.125rem;
      cursor: pointer;
    }

    .modal-body {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 16px;
      overflow-y: auto;
    }

    .modules-accordion {
      display: flex;
      flex-direction: column;
      gap: 16px;
      max-height: 320px;
      overflow-y: auto;
      padding: 8px;
      background: rgba(0, 0, 0, 0.2);
      border-radius: var(--radius-md);
      border: 1px solid var(--border-color);
    }

    .module-block {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }

    .module-title {
      font-size: 0.75rem;
      font-weight: 800;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--secondary);
    }

    .permissions-checklist {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .perm-checkbox-item {
      display: flex;
      align-items: flex-start;
      gap: 10px;
      cursor: pointer;
      font-size: 0.8125rem;
    }

    .perm-code {
      display: block;
      color: var(--text-main);
      font-family: var(--font-mono);
      font-size: 0.75rem;
    }

    .perm-desc {
      display: block;
      color: var(--text-muted);
      font-size: 0.75rem;
    }

    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      margin-top: 8px;
    }
  `]
})
export class RolesComponent implements OnInit {
  private readonly roleService = inject(RoleService);

  readonly roles = signal<Role[]>([]);
  readonly allPermissions = signal<Permission[]>([]);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly showModal = signal(false);

  newRoleName = '';
  newRoleDescription = '';
  selectedPermissions: string[] = [];

  ngOnInit(): void {
    this.loadRoles();
    this.loadPermissions();
  }

  loadRoles(): void {
    this.isLoading.set(true);
    this.roleService.getRoles().subscribe({
      next: (res) => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.roles.set(res.data);
        }
      },
      error: () => this.isLoading.set(false)
    });
  }

  loadPermissions(): void {
    this.roleService.getPermissions().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.allPermissions.set(res.data);
        }
      }
    });
  }

  getModules(): string[] {
    const modules = this.allPermissions().map(p => p.module);
    return Array.from(new Set(modules));
  }

  getPermissionsForModule(module: string): Permission[] {
    return this.allPermissions().filter(p => p.module === module);
  }

  openCreateModal(): void {
    this.newRoleName = '';
    this.newRoleDescription = '';
    this.selectedPermissions = [];
    this.errorMessage.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  isPermissionSelected(permCode: string): boolean {
    return this.selectedPermissions.includes(permCode);
  }

  togglePermission(permCode: string): void {
    if (this.selectedPermissions.includes(permCode)) {
      this.selectedPermissions = this.selectedPermissions.filter(p => p !== permCode);
    } else {
      this.selectedPermissions.push(permCode);
    }
  }

  onCreateRole(): void {
    if (!this.newRoleName || this.selectedPermissions.length === 0) return;

    this.isSaving.set(true);
    this.errorMessage.set(null);

    this.roleService.createRole({
      name: this.newRoleName.trim(),
      description: this.newRoleDescription?.trim() || undefined,
      permissionCodes: this.selectedPermissions
    }).subscribe({
      next: (res) => {
        this.isSaving.set(false);
        if (res.success) {
          this.closeModal();
          this.loadRoles();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to create role.');
        }
      },
      error: (err) => {
        this.isSaving.set(false);
        this.errorMessage.set(err.error?.errors?.[0]?.message || 'Failed to create role.');
      }
    });
  }
}
