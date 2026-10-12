import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { UserService } from '../../core/services/user.service';
import { RoleService } from '../../core/services/role.service';
import { User, Role } from '../../core/models/auth.models';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="admin-page">
      <div class="page-header">
        <div>
          <h1 class="page-title">User Management</h1>
          <p class="page-subtitle">Manage organization team members, status, and role assignments</p>
        </div>
        <button id="add-user-btn" type="button" class="btn btn-primary" (click)="openCreateModal()">
          + Add User
        </button>
      </div>

      @if (errorMessage()) {
        <div class="alert alert-danger" id="user-error-alert">
          <span>{{ errorMessage() }}</span>
        </div>
      }

      <div class="glass-panel table-container">
        <table class="data-table" id="users-table">
          <thead>
            <tr>
              <th>User</th>
              <th>Email</th>
              <th>Roles</th>
              <th>Status</th>
              <th>Last Login</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (user of users(); track user.id) {
              <tr [id]="'user-row-' + user.id">
                <td>
                  <div class="user-cell">
                    <div class="avatar">{{ user.fullName.charAt(0) }}</div>
                    <span class="font-medium">{{ user.fullName }}</span>
                  </div>
                </td>
                <td><span class="text-mono">{{ user.email }}</span></td>
                <td>
                  <div class="roles-chips">
                    @for (role of user.roles; track role) {
                      <span class="badge badge-primary">{{ role }}</span>
                    }
                  </div>
                </td>
                <td>
                  @if (user.isActive) {
                    <span class="badge badge-success">Active</span>
                  } @else {
                    <span class="badge badge-danger">Inactive</span>
                  }
                </td>
                <td>
                  <span class="text-dim">
                    {{ user.lastLoginAt ? (user.lastLoginAt | date:'medium') : 'Never' }}
                  </span>
                </td>
                <td>
                  <button
                    [id]="'toggle-user-' + user.id"
                    type="button"
                    class="btn btn-secondary btn-xs"
                    (click)="toggleUserStatus(user)"
                  >
                    {{ user.isActive ? 'Deactivate' : 'Activate' }}
                  </button>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="6" class="text-center py-8">
                  @if (isLoading()) {
                    <span>Loading organization users...</span>
                  } @else {
                    <span>No users found.</span>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>

      <!-- Create User Modal -->
      @if (showModal()) {
        <div class="modal-backdrop" (click)="closeModal()">
          <div class="modal-dialog glass-panel" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2 class="modal-title">Create New User</h2>
              <button type="button" class="btn-close" (click)="closeModal()">✕</button>
            </div>

            <form (ngSubmit)="onCreateUser()" class="modal-body">
              <div class="form-group">
                <label class="form-label" for="user-email-input">Email Address</label>
                <input
                  id="user-email-input"
                  type="email"
                  class="form-input"
                  [(ngModel)]="newUserEmail"
                  name="newUserEmail"
                  required
                  placeholder="colleague@company.com"
                />
              </div>

              <div class="form-group">
                <label class="form-label" for="user-fullname-input">Full Name</label>
                <input
                  id="user-fullname-input"
                  type="text"
                  class="form-input"
                  [(ngModel)]="newUserFullName"
                  name="newUserFullName"
                  required
                  placeholder="First and Last Name"
                />
              </div>

              <div class="form-group">
                <label class="form-label" for="user-password-input">Initial Password</label>
                <input
                  id="user-password-input"
                  type="password"
                  class="form-input"
                  [(ngModel)]="newUserPassword"
                  name="newUserPassword"
                  required
                  placeholder="At least 8 characters"
                />
              </div>

              <div class="form-group">
                <label class="form-label">Assign Roles</label>
                <div class="checkbox-group">
                  @for (role of availableRoles(); track role.id) {
                    <label class="checkbox-item">
                      <input
                        type="checkbox"
                        [checked]="isRoleSelected(role.id)"
                        (change)="toggleRoleSelection(role.id)"
                      />
                      <span>{{ role.name }}</span>
                    </label>
                  }
                </div>
              </div>

              <div class="modal-footer">
                <button type="button" class="btn btn-secondary" (click)="closeModal()">Cancel</button>
                <button
                  id="save-user-btn"
                  type="submit"
                  class="btn btn-primary"
                  [disabled]="isSaving() || !newUserEmail || !newUserFullName || !newUserPassword"
                >
                  {{ isSaving() ? 'Saving...' : 'Create User' }}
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

    .user-cell {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .avatar {
      width: 32px;
      height: 32px;
      border-radius: 50%;
      background: linear-gradient(135deg, var(--primary), var(--secondary));
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: 700;
      color: #ffffff;
      font-size: 0.8125rem;
    }

    .roles-chips {
      display: flex;
      flex-wrap: wrap;
      gap: 4px;
    }

    .font-medium {
      font-weight: 600;
    }

    .text-mono {
      font-family: var(--font-mono);
      font-size: 0.8125rem;
    }

    .text-dim {
      color: var(--text-dim);
      font-size: 0.8125rem;
    }

    .text-center {
      text-align: center;
    }

    .py-8 {
      padding: 32px 0;
    }

    .btn-xs {
      padding: 4px 8px;
      font-size: 0.75rem;
    }

    /* Modal */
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
      max-width: 500px;
      background: var(--bg-surface);
      border: 1px solid rgba(255, 255, 255, 0.15);
      border-radius: var(--radius-lg);
      overflow: hidden;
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
    }

    .checkbox-group {
      display: flex;
      flex-direction: column;
      gap: 8px;
      margin-top: 6px;
    }

    .checkbox-item {
      display: flex;
      align-items: center;
      gap: 10px;
      font-size: 0.875rem;
      color: var(--text-main);
      cursor: pointer;
    }

    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      margin-top: 8px;
    }
  `]
})
export class UsersComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly roleService = inject(RoleService);

  readonly users = signal<User[]>([]);
  readonly availableRoles = signal<Role[]>([]);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly showModal = signal(false);

  newUserEmail = '';
  newUserFullName = '';
  newUserPassword = '';
  selectedRoleIds: string[] = [];

  ngOnInit(): void {
    this.loadUsers();
    this.loadRoles();
  }

  loadUsers(): void {
    this.isLoading.set(true);
    this.userService.getUsers(1, 50).subscribe({
      next: (res) => {
        this.isLoading.set(false);
        if (res.success && res.data) {
          this.users.set(res.data.items);
        }
      },
      error: () => this.isLoading.set(false)
    });
  }

  loadRoles(): void {
    this.roleService.getRoles().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.availableRoles.set(res.data);
        }
      }
    });
  }

  toggleUserStatus(user: User): void {
    const nextStatus = !user.isActive;
    this.userService.setUserStatus(user.id, nextStatus).subscribe({
      next: (res) => {
        if (res.success) {
          user.isActive = nextStatus;
        }
      }
    });
  }

  openCreateModal(): void {
    this.newUserEmail = '';
    this.newUserFullName = '';
    this.newUserPassword = '';
    this.selectedRoleIds = [];
    this.errorMessage.set(null);
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  isRoleSelected(roleId: string): boolean {
    return this.selectedRoleIds.includes(roleId);
  }

  toggleRoleSelection(roleId: string): void {
    if (this.selectedRoleIds.includes(roleId)) {
      this.selectedRoleIds = this.selectedRoleIds.filter(id => id !== roleId);
    } else {
      this.selectedRoleIds.push(roleId);
    }
  }

  onCreateUser(): void {
    if (!this.newUserEmail || !this.newUserFullName || !this.newUserPassword) return;

    this.isSaving.set(true);
    this.errorMessage.set(null);

    this.userService.createUser({
      email: this.newUserEmail.trim(),
      fullName: this.newUserFullName.trim(),
      password: this.newUserPassword,
      roleIds: this.selectedRoleIds
    }).subscribe({
      next: (res) => {
        this.isSaving.set(false);
        if (res.success) {
          this.closeModal();
          this.loadUsers();
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Failed to create user.');
        }
      },
      error: (err) => {
        this.isSaving.set(false);
        this.errorMessage.set(err.error?.errors?.[0]?.message || 'Failed to create user.');
      }
    });
  }
}
