import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../core/services/auth.service';
import { SidebarService } from '../core/services/sidebar.service';
import { NotificationService } from '../core/services/notification.service';
import { InAppNotification, NotificationSeverity } from '../core/models/notification.models';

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
        <!-- Notifications Bell Popover -->
        <div class="notifications-wrapper">
          <button id="btn-notifications" class="btn-icon-bell" (click)="toggleNotifications()" aria-label="Notifications">
            <span class="bell-icon">🔔</span>
            @if (unreadCount() > 0) {
              <span class="unread-badge">{{ unreadCount() > 99 ? '99+' : unreadCount() }}</span>
            }
          </button>

          @if (isNotificationsOpen()) {
            <div class="notifications-flyout glass-panel">
              <div class="flyout-header">
                <div class="flyout-header-left">
                  <span class="flyout-title">Notifications</span>
                  @if (unreadCount() > 0) {
                    <span class="badge badge-info">{{ unreadCount() }} new</span>
                  }
                </div>
                @if (unreadCount() > 0) {
                  <button class="btn-mark-all" (click)="onMarkAllRead()">Mark all read</button>
                }
              </div>

              <div class="notifications-list">
                @for (item of notifications(); track item.id) {
                  <div class="notification-item" [class.unread]="!item.isRead" (click)="onNotificationClick(item)">
                    <div class="severity-indicator" [ngClass]="getSeverityClass(item.severity)"></div>
                    <div class="notification-content">
                      <span class="notification-item-title">{{ item.title }}</span>
                      <span class="notification-item-message">{{ item.message }}</span>
                      <span class="notification-item-time">{{ item.createdAtUtc | date:'short' }}</span>
                    </div>
                  </div>
                } @empty {
                  <div class="notification-empty">No notifications yet.</div>
                }
              </div>
            </div>
          }
        </div>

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

    /* Notifications Dropdown */
    .notifications-wrapper {
      position: relative;
    }

    .btn-icon-bell {
      position: relative;
      background: rgba(255, 255, 255, 0.06);
      border: 1px solid var(--border-color);
      width: 36px;
      height: 36px;
      border-radius: var(--radius-md, 6px);
      color: var(--text-main);
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 1rem;
      transition: all 0.2s ease;
    }

    .btn-icon-bell:hover {
      background: rgba(255, 255, 255, 0.12);
      border-color: rgba(99, 102, 241, 0.4);
    }

    .unread-badge {
      position: absolute;
      top: -4px;
      right: -4px;
      background: #ef4444;
      color: #ffffff;
      font-size: 0.625rem;
      font-weight: 700;
      border-radius: 10px;
      padding: 1px 5px;
      line-height: 1.2;
      box-shadow: 0 0 6px rgba(239, 68, 68, 0.6);
    }

    .notifications-flyout {
      position: absolute;
      top: 46px;
      right: 0;
      width: 320px;
      max-height: 380px;
      background: rgba(17, 24, 39, 0.96);
      border: 1px solid var(--border-color);
      border-radius: 8px;
      box-shadow: 0 10px 25px -5px rgba(0, 0, 0, 0.5);
      z-index: 100;
      display: flex;
      flex-direction: column;
      overflow: hidden;
      animation: fadeIn 0.15s ease-out;
    }

    .flyout-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 10px 14px;
      border-bottom: 1px solid var(--border-color);
      background: rgba(255, 255, 255, 0.02);
    }

    .flyout-header-left {
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .flyout-title {
      font-weight: 700;
      font-size: 0.875rem;
      color: var(--text-main);
    }

    .btn-mark-all {
      background: none;
      border: none;
      color: var(--primary);
      font-size: 0.6875rem;
      font-weight: 600;
      cursor: pointer;
      padding: 0;
    }

    .btn-mark-all:hover {
      text-decoration: underline;
    }

    .notifications-list {
      overflow-y: auto;
      max-height: 320px;
    }

    .notification-item {
      display: flex;
      gap: 10px;
      padding: 10px 14px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.04);
      cursor: pointer;
      transition: background 0.15s ease;
    }

    .notification-item:hover {
      background: rgba(255, 255, 255, 0.04);
    }

    .notification-item.unread {
      background: rgba(99, 102, 241, 0.06);
    }

    .severity-indicator {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      margin-top: 4px;
      flex-shrink: 0;
    }

    .sev-info { background: #3b82f6; }
    .sev-success { background: #10b981; }
    .sev-warning { background: #f59e0b; }
    .sev-error { background: #ef4444; }

    .notification-content {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .notification-item-title {
      font-weight: 600;
      font-size: 0.8125rem;
      color: var(--text-main);
    }

    .notification-item-message {
      font-size: 0.75rem;
      color: var(--text-muted);
      line-height: 1.3;
    }

    .notification-item-time {
      font-size: 0.6875rem;
      color: var(--text-dim);
      margin-top: 2px;
    }

    .notification-empty {
      padding: 24px;
      text-align: center;
      color: var(--text-dim);
      font-size: 0.8125rem;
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

    @keyframes fadeIn {
      from { opacity: 0; transform: translateY(-4px); }
      to { opacity: 1; transform: translateY(0); }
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

      .notifications-flyout {
        position: fixed;
        top: 64px;
        right: 10px;
        left: 10px;
        width: auto;
      }
    }
  `]
})
export class NavbarComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly notificationService = inject(NotificationService);
  readonly sidebarService = inject(SidebarService);

  readonly user = this.authService.currentUser;
  readonly unreadCount = this.notificationService.unreadCount;
  readonly notifications = this.notificationService.notifications;
  readonly isNotificationsOpen = signal<boolean>(false);

  ngOnInit(): void {
    if (this.authService.isAuthenticated()) {
      this.notificationService.refreshUnreadCount().subscribe();
      this.notificationService.loadNotifications().subscribe();
    }
  }

  toggleNotifications(): void {
    const next = !this.isNotificationsOpen();
    this.isNotificationsOpen.set(next);
    if (next) {
      this.notificationService.loadNotifications().subscribe();
      this.notificationService.refreshUnreadCount().subscribe();
    }
  }

  onMarkAllRead(): void {
    this.notificationService.markAllAsRead().subscribe();
  }

  onNotificationClick(item: InAppNotification): void {
    if (!item.isRead) {
      this.notificationService.markAsRead(item.id).subscribe();
    }
  }

  getSeverityClass(severity: NotificationSeverity): string {
    switch (severity) {
      case NotificationSeverity.Success: return 'sev-success';
      case NotificationSeverity.Warning: return 'sev-warning';
      case NotificationSeverity.Error: return 'sev-error';
      default: return 'sev-info';
    }
  }

  onLogout(): void {
    this.authService.logout();
  }
}
