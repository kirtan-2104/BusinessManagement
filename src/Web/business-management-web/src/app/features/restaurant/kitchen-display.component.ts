import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestaurantService } from '../../core/services/restaurant.service';
import { ToastService } from '../../core/services/toast.service';
import {
  KitchenOrderTicket,
  PreparationStation,
  KotStatus
} from '../../core/models/restaurant.models';

@Component({
  selector: 'app-kitchen-display',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="kds-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">👨‍🍳</span>
            <div>
              <h1 class="page-title">Kitchen Display System (KDS)</h1>
              <p class="page-subtitle">Live real-time ticket board, station routing, preparation timers, and bump bar</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadTickets()">
            <span class="icon">🔄</span> Refresh
          </button>
          <div class="auto-refresh-pill">
            <span class="pulse-indicator"></span> Live Auto-Sync
          </div>
        </div>
      </header>

      <!-- STATION SELECTOR CHIPS & STATS -->
      <div class="kds-top-bar">
        <div class="station-chips">
          <button
            class="chip"
            [class.active]="selectedStation() === null"
            (click)="filterStation(null)"
          >
            All Stations ({{ tickets().length }})
          </button>
          <button
            class="chip"
            [class.active]="selectedStation() === PreparationStation.HotKitchen"
            (click)="filterStation(PreparationStation.HotKitchen)"
          >
            🔥 Hot Kitchen ({{ getStationCount(PreparationStation.HotKitchen) }})
          </button>
          <button
            class="chip"
            [class.active]="selectedStation() === PreparationStation.ColdPantry"
            (click)="filterStation(PreparationStation.ColdPantry)"
          >
            🥗 Cold Pantry ({{ getStationCount(PreparationStation.ColdPantry) }})
          </button>
          <button
            class="chip"
            [class.active]="selectedStation() === PreparationStation.Bar"
            (click)="filterStation(PreparationStation.Bar)"
          >
            🍸 Bar ({{ getStationCount(PreparationStation.Bar) }})
          </button>
          <button
            class="chip"
            [class.active]="selectedStation() === PreparationStation.DessertStation"
            (click)="filterStation(PreparationStation.DessertStation)"
          >
            🍰 Dessert ({{ getStationCount(PreparationStation.DessertStation) }})
          </button>
        </div>

        <div class="kds-metrics">
          <div class="metric-chip chip-warning">
            <span>In Preparation:</span>
            <b>{{ getCountByStatus(KotStatus.InPreparation) }}</b>
          </div>
          <div class="metric-chip chip-success">
            <span>Ready for Pickup:</span>
            <b>{{ getCountByStatus(KotStatus.Ready) }}</b>
          </div>
        </div>
      </div>

      <!-- KDS TICKETS GRID -->
      <div class="kds-board">
        @for (ticket of filteredTickets(); track ticket.id) {
          <div class="ticket-card" [ngClass]="getTicketStatusClass(ticket.status)">
            <!-- TICKET HEADER -->
            <div class="ticket-header">
              <div class="ticket-title-row">
                <span class="table-badge">Table {{ ticket.tableNumber }}</span>
                <span class="kot-number">{{ ticket.kotNumber }}</span>
              </div>
              <div class="ticket-station-row">
                <span class="station-tag">{{ getStationText(ticket.station) }}</span>
                <span class="timer-badge" [ngClass]="getTimerClass(ticket)">
                  ⏱️ {{ getTicketElapsed(ticket) }}m
                </span>
              </div>
            </div>

            <!-- TICKET ITEMS LIST -->
            <div class="ticket-items">
              @for (item of ticket.items; track item.id) {
                <div class="ticket-item-row">
                  <span class="item-qty">{{ item.quantity }}x</span>
                  <div class="item-details">
                    <span class="item-name">{{ item.itemName }}</span>
                    @if (item.specialInstructions) {
                      <span class="special-instruction">⚠️ {{ item.specialInstructions }}</span>
                    }
                  </div>
                </div>
              }
            </div>

            <!-- TICKET FOOTER & BUMP ACTIONS -->
            <div class="ticket-footer">
              <span class="status-indicator">{{ getStatusText(ticket.status) }}</span>

              <div class="action-buttons">
                @if (ticket.status === KotStatus.Placed) {
                  <button class="btn btn-primary btn-sm" (click)="advanceStatus(ticket, KotStatus.InPreparation)">
                    🍳 Start Prep
                  </button>
                } @else if (ticket.status === KotStatus.InPreparation) {
                  <button class="btn btn-warning btn-sm" (click)="advanceStatus(ticket, KotStatus.Ready)">
                    ✅ Mark Ready
                  </button>
                } @else if (ticket.status === KotStatus.Ready) {
                  <button class="btn btn-success btn-sm" (click)="advanceStatus(ticket, KotStatus.Served)">
                    🛎️ Bump / Served
                  </button>
                }
              </div>
            </div>
          </div>
        } @empty {
          <div class="empty-kds">
            <span class="empty-icon">🍳</span>
            <h3>All Caught Up!</h3>
            <p>No active kitchen order tickets pending in this station.</p>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .kds-container {
      padding: 1.5rem;
      max-width: 1700px;
      margin: 0 auto;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.25rem;
    }

    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 1rem;
    }

    .module-icon {
      font-size: 2.2rem;
      background: #eff6ff;
      border-radius: 12px;
      padding: 0.5rem;
    }

    .page-title {
      font-size: 1.5rem;
      font-weight: 700;
      color: #1e293b;
      margin: 0;
    }

    .page-subtitle {
      color: #64748b;
      margin: 0.25rem 0 0;
      font-size: 0.875rem;
    }

    .header-actions {
      display: flex;
      align-items: center;
      gap: 1rem;
    }

    .auto-refresh-pill {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      background: #f0fdf4;
      border: 1px solid #bbf7d0;
      color: #166534;
      padding: 0.4rem 0.85rem;
      border-radius: 999px;
      font-size: 0.8rem;
      font-weight: 600;
    }

    .pulse-indicator {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: #10b981;
      box-shadow: 0 0 0 0 rgba(16, 185, 129, 0.7);
      animation: pulse 1.5s infinite;
    }

    @keyframes pulse {
      0% { transform: scale(0.95); box-shadow: 0 0 0 0 rgba(16, 185, 129, 0.7); }
      70% { transform: scale(1); box-shadow: 0 0 0 6px rgba(16, 185, 129, 0); }
      100% { transform: scale(0.95); box-shadow: 0 0 0 0 rgba(16, 185, 129, 0); }
    }

    .kds-top-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 2px solid #e2e8f0;
      padding-bottom: 0.75rem;
      margin-bottom: 1.5rem;
      flex-wrap: wrap;
      gap: 1rem;
    }

    .station-chips {
      display: flex;
      gap: 0.5rem;
      overflow-x: auto;
    }

    .chip {
      background: #f1f5f9;
      border: none;
      padding: 0.5rem 1rem;
      border-radius: 999px;
      font-size: 0.85rem;
      font-weight: 600;
      color: #475569;
      cursor: pointer;
      white-space: nowrap;
      transition: all 0.2s;
    }

    .chip.active {
      background: #1e293b;
      color: white;
    }

    .kds-metrics {
      display: flex;
      gap: 0.75rem;
    }

    .metric-chip {
      padding: 0.35rem 0.75rem;
      border-radius: 6px;
      font-size: 0.8rem;
      display: flex;
      gap: 0.4rem;
      align-items: center;
    }

    .chip-warning { background: #fef3c7; color: #92400e; }
    .chip-success { background: #dcfce7; color: #166534; }

    /* TICKETS BOARD */
    .kds-board {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 1.25rem;
    }

    .ticket-card {
      background: white;
      border-radius: 12px;
      border: 2px solid #e2e8f0;
      box-shadow: 0 4px 6px -1px rgba(0,0,0,0.05);
      display: flex;
      flex-direction: column;
      overflow: hidden;
      transition: all 0.2s ease;
    }

    .ticket-card:hover {
      box-shadow: 0 10px 15px -3px rgba(0,0,0,0.1);
    }

    .ticket-header {
      padding: 0.85rem 1rem;
      background: #f8fafc;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      flex-direction: column;
      gap: 0.4rem;
    }

    .ticket-title-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .table-badge {
      font-size: 1.1rem;
      font-weight: 800;
      color: #0f172a;
    }

    .kot-number {
      font-family: monospace;
      font-size: 0.8rem;
      font-weight: 600;
      background: #e2e8f0;
      padding: 0.15rem 0.4rem;
      border-radius: 4px;
      color: #334155;
    }

    .ticket-station-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .station-tag {
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      color: #64748b;
    }

    .timer-badge {
      font-size: 0.8rem;
      font-weight: 700;
      padding: 0.2rem 0.5rem;
      border-radius: 999px;
    }

    .timer-green { background: #dcfce7; color: #166534; }
    .timer-yellow { background: #fef3c7; color: #92400e; }
    .timer-red { background: #fee2e2; color: #991b1b; animation: timerBlink 2s infinite; }

    @keyframes timerBlink {
      50% { opacity: 0.6; }
    }

    .ticket-items {
      padding: 1rem;
      display: flex;
      flex-direction: column;
      gap: 0.6rem;
      flex: 1;
    }

    .ticket-item-row {
      display: flex;
      gap: 0.6rem;
      align-items: flex-start;
      border-bottom: 1px solid #f1f5f9;
      padding-bottom: 0.5rem;
    }

    .item-qty {
      font-size: 1.05rem;
      font-weight: 800;
      color: #2563eb;
      min-width: 24px;
    }

    .item-details {
      display: flex;
      flex-direction: column;
      gap: 0.15rem;
    }

    .item-name {
      font-weight: 600;
      font-size: 0.95rem;
      color: #1e293b;
    }

    .special-instruction {
      font-size: 0.75rem;
      font-weight: 600;
      color: #dc2626;
      background: #fef2f2;
      padding: 0.15rem 0.4rem;
      border-radius: 4px;
      width: fit-content;
    }

    .ticket-footer {
      padding: 0.75rem 1rem;
      background: #f8fafc;
      border-top: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .status-indicator {
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      color: #64748b;
    }

    /* STATUS BORDERS */
    .status-placed { border-top: 4px solid #3b82f6; }
    .status-prep { border-top: 4px solid #f59e0b; }
    .status-ready { border-top: 4px solid #10b981; }

    .btn {
      padding: 0.4rem 0.85rem;
      border-radius: 6px;
      font-size: 0.85rem;
      font-weight: 600;
      border: none;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 0.35rem;
      transition: all 0.2s;
    }

    .btn-primary { background: #2563eb; color: white; }
    .btn-primary:hover { background: #1d4ed8; }
    .btn-secondary { background: white; border: 1px solid #cbd5e1; color: #334155; }
    .btn-warning { background: #f59e0b; color: white; }
    .btn-warning:hover { background: #d97706; }
    .btn-success { background: #10b981; color: white; }
    .btn-success:hover { background: #059669; }
    .btn-sm { padding: 0.35rem 0.7rem; font-size: 0.8rem; }

    .empty-kds {
      grid-column: 1 / -1;
      text-align: center;
      padding: 4rem 1rem;
      color: #94a3b8;
    }

    .empty-icon {
      font-size: 3.5rem;
      display: block;
      margin-bottom: 0.5rem;
    }
  `]
})
export class KitchenDisplayComponent implements OnInit, OnDestroy {
  private readonly restaurantService = inject(RestaurantService);
  private readonly toastService = inject(ToastService);

  readonly PreparationStation = PreparationStation;
  readonly KotStatus = KotStatus;

  tickets = signal<KitchenOrderTicket[]>([]);
  selectedStation = signal<PreparationStation | null>(null);
  private timerHandle: any = null;

  ngOnInit(): void {
    this.loadTickets();
    // Auto refresh every 10 seconds for live kitchen updates
    this.timerHandle = setInterval(() => {
      this.loadTickets(true);
    }, 10000);
  }

  ngOnDestroy(): void {
    if (this.timerHandle) {
      clearInterval(this.timerHandle);
    }
  }

  loadTickets(silent = false): void {
    this.restaurantService.getKdsTickets(this.selectedStation() ?? undefined).subscribe({
      next: (res) => {
        if (res.data) {
          this.tickets.set(res.data);
        }
      },
      error: () => {
        if (!silent) this.toastService.error('Failed to load kitchen tickets');
      }
    });
  }

  filterStation(station: PreparationStation | null): void {
    this.selectedStation.set(station);
    this.loadTickets();
  }

  filteredTickets(): KitchenOrderTicket[] {
    if (this.selectedStation() === null) return this.tickets();
    return this.tickets().filter(t => t.station === this.selectedStation());
  }

  getStationCount(station: PreparationStation): number {
    return this.tickets().filter(t => t.station === station).length;
  }

  getCountByStatus(status: KotStatus): number {
    return this.tickets().filter(t => t.status === status).length;
  }

  advanceStatus(ticket: KitchenOrderTicket, newStatus: KotStatus): void {
    this.restaurantService.updateKotStatus(ticket.id, newStatus).subscribe({
      next: () => {
        const text = newStatus === KotStatus.InPreparation
          ? 'Prep Started'
          : newStatus === KotStatus.Ready
            ? 'Order Ready for Pickup'
            : 'Ticket Served';
        this.toastService.success(`${ticket.kotNumber}: ${text}`);
        this.loadTickets(true);
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to update ticket status')
    });
  }

  getTicketElapsed(ticket: KitchenOrderTicket): number {
    const fired = new Date(ticket.firedAt).getTime();
    const now = Date.now();
    return Math.max(0, Math.floor((now - fired) / 60000));
  }

  getTimerClass(ticket: KitchenOrderTicket): string {
    const elapsed = this.getTicketElapsed(ticket);
    if (elapsed > 15) return 'timer-red';
    if (elapsed > 8) return 'timer-yellow';
    return 'timer-green';
  }

  getStationText(station: PreparationStation): string {
    switch (station) {
      case PreparationStation.HotKitchen: return 'Hot Kitchen';
      case PreparationStation.ColdPantry: return 'Cold Pantry';
      case PreparationStation.Bar: return 'Bar';
      case PreparationStation.Bakery: return 'Bakery';
      case PreparationStation.DessertStation: return 'Dessert Station';
      default: return 'Station';
    }
  }

  getStatusText(status: KotStatus): string {
    switch (status) {
      case KotStatus.Placed: return 'New Order';
      case KotStatus.InPreparation: return 'Cooking...';
      case KotStatus.Ready: return 'Ready for Pickup';
      case KotStatus.Served: return 'Served';
      default: return '';
    }
  }

  getTicketStatusClass(status: KotStatus): string {
    switch (status) {
      case KotStatus.Placed: return 'status-placed';
      case KotStatus.InPreparation: return 'status-prep';
      case KotStatus.Ready: return 'status-ready';
      default: return '';
    }
  }
}
