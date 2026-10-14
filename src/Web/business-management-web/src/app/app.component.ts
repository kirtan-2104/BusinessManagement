import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './core/services/auth.service';
import { NavbarComponent } from './layout/navbar.component';
import { SidebarComponent } from './layout/sidebar.component';

import { ToastContainerComponent } from './layout/toast-container.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, NavbarComponent, SidebarComponent, ToastContainerComponent],
  template: `
    <app-toast-container></app-toast-container>
    @if (authService.isAuthenticated()) {
      <div class="app-layout">
        <app-navbar></app-navbar>
        <div class="main-layout">
          <app-sidebar></app-sidebar>
          <main class="content-area">
            <router-outlet></router-outlet>
          </main>
        </div>
      </div>
    } @else {
      <router-outlet></router-outlet>
    }
  `,
  styles: [`
    .app-layout {
      min-height: 100vh;
      display: flex;
      flex-direction: column;
    }

    .main-layout {
      display: flex;
      flex: 1;
    }

    .content-area {
      flex: 1;
      height: calc(100vh - 64px);
      overflow-y: auto;
      background: radial-gradient(circle at top right, rgba(99, 102, 241, 0.05) 0%, transparent 70%), var(--bg-app);
    }
  `]
})
export class AppComponent {
  readonly authService = inject(AuthService);
}
