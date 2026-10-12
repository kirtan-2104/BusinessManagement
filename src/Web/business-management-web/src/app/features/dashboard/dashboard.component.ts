import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="dashboard-page">
      <div class="welcome-banner glass-panel">
        <div class="banner-content">
          <span class="badge badge-primary">Platform Verified • Multi-Tenant Active</span>
          <h1 class="welcome-title">Welcome back, {{ user()?.fullName }}</h1>
          <p class="welcome-subtitle">
            Authenticated as <strong>{{ user()?.email }}</strong> in Organization Tenant ID
            <code class="tenant-chip">{{ user()?.tenantId }}</code>
          </p>
        </div>
      </div>

      <div class="metrics-grid">
        <div class="metric-card glass-panel">
          <div class="metric-icon">🛡️</div>
          <div class="metric-info">
            <span class="metric-label">Assigned Roles</span>
            <div class="chips-row">
              @for (role of user()?.roles; track role) {
                <span class="badge badge-primary">{{ role }}</span>
              }
            </div>
          </div>
        </div>

        <div class="metric-card glass-panel">
          <div class="metric-icon">🏢</div>
          <div class="metric-info">
            <span class="metric-label">Authorized Branches</span>
            <span class="metric-value">{{ user()?.branchIds?.length || 0 }} Branch(es)</span>
          </div>
        </div>

        <div class="metric-card glass-panel">
          <div class="metric-icon">🔑</div>
          <div class="metric-info">
            <span class="metric-label">Granular Permissions</span>
            <span class="metric-value">{{ user()?.permissions?.length || 0 }} Granted</span>
          </div>
        </div>
      </div>

      <div class="permissions-card glass-panel">
        <h2 class="card-title">Granted Permission Claims (Server Enforced)</h2>
        <div class="permissions-chips">
          @for (perm of user()?.permissions; track perm) {
            <span class="badge badge-secondary">{{ perm }}</span>
          } @empty {
            <p class="empty-hint">No explicit permissions listed (full admin privileges apply).</p>
          }
        </div>
      </div>
    </div>
  `,
  styles: [`
    .dashboard-page {
      padding: 32px;
      display: flex;
      flex-direction: column;
      gap: 24px;
    }

    .welcome-banner {
      padding: 32px;
      background: radial-gradient(circle at top right, rgba(99, 102, 241, 0.15) 0%, transparent 60%), var(--bg-card);
      border: 1px solid rgba(255, 255, 255, 0.1);
    }

    .welcome-title {
      font-size: 1.75rem;
      font-weight: 800;
      color: var(--text-main);
      margin: 12px 0 6px 0;
    }

    .welcome-subtitle {
      font-size: 0.9375rem;
      color: var(--text-muted);
    }

    .tenant-chip {
      font-family: var(--font-mono);
      font-size: 0.8125rem;
      background: rgba(0, 0, 0, 0.3);
      padding: 2px 6px;
      border-radius: 4px;
      color: var(--secondary);
    }

    .metrics-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
      gap: 20px;
    }

    .metric-card {
      padding: 24px;
      display: flex;
      align-items: center;
      gap: 20px;
    }

    .metric-icon {
      font-size: 2rem;
      width: 52px;
      height: 52px;
      display: flex;
      align-items: center;
      justify-content: center;
      background: rgba(255, 255, 255, 0.05);
      border-radius: var(--radius-md);
      border: 1px solid var(--border-color);
    }

    .metric-info {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .metric-label {
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-muted);
    }

    .metric-value {
      font-size: 1.25rem;
      font-weight: 700;
      color: var(--text-main);
    }

    .chips-row {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
      margin-top: 4px;
    }

    .permissions-card {
      padding: 28px;
    }

    .card-title {
      font-size: 1.125rem;
      font-weight: 700;
      color: var(--text-main);
      margin-bottom: 16px;
    }

    .permissions-chips {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }

    .empty-hint {
      color: var(--text-muted);
      font-size: 0.875rem;
    }
  `]
})
export class DashboardComponent {
  private readonly authService = inject(AuthService);

  readonly user = this.authService.currentUser;
}
