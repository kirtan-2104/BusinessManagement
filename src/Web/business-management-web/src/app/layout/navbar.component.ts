import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../core/services/auth.service';
import { SidebarService } from '../core/services/sidebar.service';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule],
  template: `
    <header class="navbar glass-panel">
      <div class="nav-brand-container">
        <button id="btn-sidebar-toggle" class="btn-sidebar-toggle" (click)="sidebarService.toggle()" aria-label="Toggle navigation menu">
          <span>☰</span>
        </button>

        <div class="nav-brand">
          <span class="brand-badge">SaaS</span>
          <span class="brand-text">Business Management</span>
        </div>
      </div>

      <div class="nav-center">
        @if (user(); as u) {
          <div class="tenant-chip" title="Active Tenant ID: {{ u.tenantId }}">
            <span class="tenant-icon">🏢</span>
            <span class="tenant-label">Tenant</span>
            <span class="tenant-val">{{ u.tenantId | slice:0:8 }}</span>
            <span class="active-dot"></span>
          </div>
        }
      </div>

      <div class="nav-user">
        @if (user(); as u) {
          <div class="user-meta">
            <span class="user-name">{{ u.fullName }}</span>
            <div class="user-roles">
              @for (role of u.roles; track role) {
                <span class="badge badge-primary">{{ role }}</span>
              }
            </div>
          </div>

          <button id="logout-btn" type="button" class="btn btn-secondary btn-sm" (click)="onLogout()">
            Sign Out
          </button>
        }
      </div>
    </header>
  `,
  styles: [`
    .navbar {
      height: 64px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0 20px;
      border-radius: 0;
      border-top: none;
      border-left: none;
      border-right: none;
      border-bottom: 1px solid var(--border-color);
      background: rgba(17, 24, 39, 0.88);
      backdrop-filter: blur(12px);
      position: sticky;
      top: 0;
      z-index: 50;
      gap: 16px;
    }

    .nav-brand-container {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .btn-sidebar-toggle {
      display: none;
      align-items: center;
      justify-content: center;
      width: 36px;
      height: 36px;
      border-radius: var(--radius-md, 6px);
      background: rgba(255, 255, 255, 0.06);
      border: 1px solid var(--border-color);
      color: var(--text-main);
      font-size: 1.25rem;
      cursor: pointer;
      transition: all 0.2s ease;
    }

    .btn-sidebar-toggle:hover {
      background: rgba(255, 255, 255, 0.12);
      border-color: rgba(99, 102, 241, 0.4);
    }

    .nav-brand {
      display: flex;
      align-items: center;
      gap: 10px;
    }

    .brand-badge {
      font-size: 0.6875rem;
      font-weight: 800;
      padding: 3px 7px;
      border-radius: 4px;
      background: linear-gradient(135deg, var(--primary), var(--secondary));
      color: #ffffff;
      letter-spacing: 0.05em;
    }

    .brand-text {
      font-weight: 700;
      font-size: 1rem;
      color: var(--text-main);
      white-space: nowrap;
    }

    .nav-center {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .tenant-chip {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 4px 10px;
      border-radius: 20px;
      background: rgba(99, 102, 241, 0.1);
      border: 1px solid rgba(99, 102, 241, 0.25);
      font-size: 0.75rem;
      color: var(--text-muted);
    }

    .tenant-icon {
      font-size: 0.8125rem;
    }

    .tenant-label {
      color: var(--text-dim);
      font-weight: 600;
      text-transform: uppercase;
      font-size: 0.6875rem;
    }

    .tenant-val {
      color: var(--text-main);
      font-family: monospace;
      font-weight: 600;
    }

    .active-dot {
      width: 6px;
      height: 6px;
      border-radius: 50%;
      background: #10b981;
      box-shadow: 0 0 6px rgba(16, 185, 129, 0.8);
      margin-left: 2px;
    }

    .nav-user {
      display: flex;
      align-items: center;
      gap: 16px;
    }

    .user-meta {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
      gap: 2px;
    }

    .user-name {
      font-weight: 600;
      font-size: 0.875rem;
      color: var(--text-main);
      white-space: nowrap;
    }

    .user-roles {
      display: flex;
      gap: 4px;
    }

    .btn-sm {
      padding: 6px 12px;
      font-size: 0.8125rem;
      white-space: nowrap;
    }

    @media (max-width: 768px) {
      .btn-sidebar-toggle {
        display: flex;
      }

      .tenant-chip {
        display: none;
      }

      .user-meta {
        display: none;
      }
    }
  `]
})
export class NavbarComponent {
  private readonly authService = inject(AuthService);
  readonly sidebarService = inject(SidebarService);

  readonly user = this.authService.currentUser;

  onLogout(): void {
    this.authService.logout();
  }
}
