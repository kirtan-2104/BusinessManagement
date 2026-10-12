import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../core/services/auth.service';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule],
  template: `
    <header class="navbar glass-panel">
      <div class="nav-brand">
        <span class="brand-badge">SaaS</span>
        <span class="brand-text">Business Management</span>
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
      padding: 0 24px;
      border-radius: 0;
      border-top: none;
      border-left: none;
      border-right: none;
      border-bottom: 1px solid var(--border-color);
      background: rgba(17, 24, 39, 0.85);
      position: sticky;
      top: 0;
      z-index: 50;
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
    }

    .user-roles {
      display: flex;
      gap: 4px;
    }

    .btn-sm {
      padding: 6px 12px;
      font-size: 0.8125rem;
    }
  `]
})
export class NavbarComponent {
  private readonly authService = inject(AuthService);

  readonly user = this.authService.currentUser;

  onLogout(): void {
    this.authService.logout();
  }
}
