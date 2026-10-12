import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="login-wrapper">
      <div class="login-card glass-panel">
        <div class="brand-header">
          <div class="brand-logo">BM</div>
          <h1 class="brand-title">Business Management SaaS</h1>
          <p class="brand-subtitle">Enterprise Multi-Tenant Business Management Platform</p>
        </div>

        @if (errorMessage()) {
          <div class="alert alert-danger" id="login-error-alert">
            <span class="alert-icon">⚠️</span>
            <span>{{ errorMessage() }}</span>
          </div>
        }

        <form (ngSubmit)="onSubmit()" class="login-form">
          <div class="form-group">
            <label class="form-label" for="login-tenant-code">Organization Code (Optional)</label>
            <input
              id="login-tenant-code"
              type="text"
              class="form-input"
              [(ngModel)]="tenantCode"
              name="tenantCode"
              placeholder="e.g. POLYMER-TRADING"
            />
          </div>

          <div class="form-group">
            <label class="form-label" for="login-email">Email Address</label>
            <input
              id="login-email"
              type="email"
              class="form-input"
              [(ngModel)]="email"
              name="email"
              required
              placeholder="name@company.com"
            />
          </div>

          <div class="form-group">
            <label class="form-label" for="login-password">Password</label>
            <input
              id="login-password"
              type="password"
              class="form-input"
              [(ngModel)]="password"
              name="password"
              required
              placeholder="••••••••••••"
            />
          </div>

          <button
            id="login-submit-btn"
            type="submit"
            class="btn btn-primary w-full"
            [disabled]="isLoading() || !email || !password"
          >
            @if (isLoading()) {
              <span class="spinner"></span> Signing In...
            } @else {
              Sign In to Organization
            }
          </button>

          <div class="demo-box">
            <p class="demo-title">Quick Demo Login</p>
            <button
              id="demo-fill-btn"
              type="button"
              class="btn btn-secondary btn-sm w-full"
              (click)="fillDemoCredentials()"
            >
              Fill Demo: Polymer Enterprises (Admin)
            </button>
          </div>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .login-wrapper {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 24px;
      background: radial-gradient(circle at top center, rgba(99, 102, 241, 0.15) 0%, transparent 70%), var(--bg-app);
    }

    .login-card {
      width: 100%;
      max-width: 440px;
      padding: 40px;
      border: 1px solid rgba(255, 255, 255, 0.1);
      box-shadow: 0 20px 40px rgba(0, 0, 0, 0.5);
    }

    .brand-header {
      text-align: center;
      margin-bottom: 28px;
    }

    .brand-logo {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 52px;
      height: 52px;
      background: linear-gradient(135deg, var(--primary), var(--secondary));
      border-radius: var(--radius-md);
      font-weight: 800;
      font-size: 1.25rem;
      color: #ffffff;
      box-shadow: 0 4px 16px var(--primary-glow);
      margin-bottom: 12px;
    }

    .brand-title {
      font-size: 1.375rem;
      font-weight: 700;
      color: var(--text-main);
      margin-bottom: 4px;
    }

    .brand-subtitle {
      font-size: 0.8125rem;
      color: var(--text-muted);
    }

    .w-full {
      width: 100%;
    }

    .alert {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 12px 14px;
      border-radius: var(--radius-md);
      font-size: 0.8125rem;
      margin-bottom: 20px;
    }

    .alert-danger {
      background: var(--danger-bg);
      border: 1px solid rgba(239, 68, 68, 0.3);
      color: #f87171;
    }

    .demo-box {
      margin-top: 24px;
      padding-top: 20px;
      border-top: 1px solid var(--border-color);
      text-align: center;
    }

    .demo-title {
      font-size: 0.75rem;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-dim);
      margin-bottom: 10px;
      font-weight: 600;
    }

    .btn-sm {
      padding: 7px 12px;
      font-size: 0.75rem;
    }

    .spinner {
      display: inline-block;
      width: 14px;
      height: 14px;
      border: 2px solid rgba(255, 255, 255, 0.3);
      border-top-color: #ffffff;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }

    @keyframes spin {
      to { transform: rotate(360deg); }
    }
  `]
})
export class LoginComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  tenantCode = '';
  email = '';
  password = '';
  isLoading = signal(false);
  errorMessage = signal<string | null>(null);

  fillDemoCredentials(): void {
    this.tenantCode = 'POLYMER-TRADING';
    this.email = 'admin@polymerenterprises.com';
    this.password = 'DemoAdmin#2026';
    this.errorMessage.set(null);
  }

  onSubmit(): void {
    if (!this.email || !this.password) return;

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.authService.login({
      tenantCode: this.tenantCode ? this.tenantCode.trim() : undefined,
      email: this.email.trim(),
      password: this.password
    }).subscribe({
      next: (res) => {
        this.isLoading.set(false);
        if (res.success) {
          this.router.navigate(['/dashboard']);
        } else {
          this.errorMessage.set(res.errors?.[0]?.message || 'Authentication failed.');
        }
      },
      error: (err) => {
        this.isLoading.set(false);
        const errMessage = err.error?.errors?.[0]?.message || 'Invalid credentials or organization not found.';
        this.errorMessage.set(errMessage);
      }
    });
  }
}
