import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestaurantService } from '../../core/services/restaurant.service';
import { ToastService } from '../../core/services/toast.service';
import {
  DiningTable,
  TableStatus,
  MenuItem,
  RestaurantOrder,
  RestaurantOrderItem,
  OrderType,
  RestaurantOrderStatus,
  SplitType,
  SplitBillResult,
  CreateTableRequest,
  AddOrderItemRequest,
  SettleOrderRequest,
  SplitBillRequest
} from '../../core/models/restaurant.models';

@Component({
  selector: 'app-floor-plan-pos',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="floor-plan-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">🍽️</span>
            <div>
              <h1 class="page-title">Dining Floor Plan & POS</h1>
              <p class="page-subtitle">Interactive table layout, real-time seating, fast ordering, and guest checkout</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="refreshAll()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-primary" (click)="openCreateTableModal()">
            <span class="icon">➕</span> Add Table
          </button>
        </div>
      </header>

      <!-- SECTION TABS & STATS -->
      <div class="top-bar">
        <div class="section-tabs">
          @for (sec of sections(); track sec) {
            <button
              class="sec-tab"
              [class.active]="selectedSection() === sec"
              (click)="selectSection(sec)"
            >
              {{ sec }}
              <span class="sec-count">{{ getTablesCountForSection(sec) }}</span>
            </button>
          }
        </div>

        <div class="legend-bar">
          <span class="legend-item"><span class="dot dot-avail"></span> Available ({{ getCountByStatus(TableStatus.Available) }})</span>
          <span class="legend-item"><span class="dot dot-occ"></span> Occupied ({{ getCountByStatus(TableStatus.Occupied) }})</span>
          <span class="legend-item"><span class="dot dot-bill"></span> Bill Requested ({{ getCountByStatus(TableStatus.BillRequested) }})</span>
          <span class="legend-item"><span class="dot dot-clean"></span> Needs Cleaning ({{ getCountByStatus(TableStatus.CleaningRequired) }})</span>
        </div>
      </div>

      <!-- MAIN CONTENT: FLOOR PLAN + POS DRAWER -->
      <div class="layout-split" [class.drawer-open]="selectedTable() !== null">
        <!-- TABLES GRID -->
        <div class="tables-grid">
          @for (table of filteredTables(); track table.id) {
            <div
              class="table-card"
              [ngClass]="getTableStatusClass(table.status)"
              [class.selected]="selectedTable()?.id === table.id"
              (click)="onTableClick(table)"
            >
              <div class="table-card-header">
                <span class="table-num">{{ table.tableNumber }}</span>
                <span class="seat-badge">👥 {{ table.seatingCapacity }}</span>
              </div>

              <div class="table-card-body">
                <span class="table-status-label">{{ getTableStatusText(table.status) }}</span>
                @if (table.status === TableStatus.Occupied) {
                  <span class="active-pulse">● Active Order</span>
                }
              </div>

              <div class="table-card-footer">
                <span class="sec-tag">{{ table.sectionName }}</span>
                @if (table.status === TableStatus.CleaningRequired) {
                  <button class="btn-clean" (click)="markCleaningDone(table, $event)" title="Mark Cleaned">
                    🧹 Cleaned
                  </button>
                }
              </div>
            </div>
          } @empty {
            <div class="empty-state">
              <span class="empty-icon">🪑</span>
              <p>No tables configured in this section.</p>
              <button class="btn btn-primary" (click)="openCreateTableModal()">Create Table</button>
            </div>
          }
        </div>

        <!-- POS DRAWER (WHEN TABLE SELECTED) -->
        @if (selectedTable(); as table) {
          <div class="pos-drawer">
            <div class="drawer-header">
              <div class="drawer-title">
                <h3>Table {{ table.tableNumber }}</h3>
                <span class="drawer-subtitle">{{ table.sectionName }} • {{ table.seatingCapacity }} Seats</span>
              </div>
              <button class="btn-close" (click)="closeDrawer()">✕</button>
            </div>

            <!-- IF TABLE AVAILABLE: SEATING PANEL -->
            @if (table.status === TableStatus.Available || (!activeOrder && table.status !== TableStatus.Occupied)) {
              <div class="seating-panel">
                <h4>Seat Guests & Open Order</h4>
                <div class="form-group">
                  <label>Guest Count:</label>
                  <input type="number" min="1" [max]="table.seatingCapacity * 2" [(ngModel)]="newOrderGuestCount" />
                </div>
                <div class="form-group">
                  <label>Customer Name (Optional):</label>
                  <input type="text" placeholder="e.g. John Doe" [(ngModel)]="newOrderCustomerName" />
                </div>
                <div class="form-group">
                  <label>Notes / Preferences:</label>
                  <input type="text" placeholder="e.g. Birthday, quiet table" [(ngModel)]="newOrderNotes" />
                </div>
                <button class="btn btn-primary btn-block" (click)="seatGuestsAndOpenOrder(table)">
                  🚀 Seat Guests & Open Order
                </button>
              </div>
            } @else if (activeOrder) {
              <!-- ACTIVE ORDER POS WORKFLOW -->
              <div class="active-order-view">
                <!-- ORDER METADATA -->
                <div class="order-meta-bar">
                  <span class="order-code">Order #{{ activeOrder.orderNumber }}</span>
                  <span class="order-status-badge">{{ getOrderStatusText(activeOrder.status) }}</span>
                </div>

                <!-- MENU SELECTOR ACCORDION / TABS -->
                <div class="pos-menu-section">
                  <div class="category-chips">
                    @for (cat of menuCategories(); track cat) {
                      <button
                        class="chip-btn"
                        [class.active]="selectedCategory() === cat"
                        (click)="selectCategory(cat)"
                      >
                        {{ cat }}
                      </button>
                    }
                  </div>

                  <div class="menu-items-scroll">
                    @for (item of filteredMenuItems(); track item.id) {
                      <div class="menu-item-tile" (click)="addItemToOrder(item)">
                        <div class="item-meta">
                          <span class="item-name">{{ item.name }}</span>
                          @if (item.allergenInfo) {
                            <span class="item-allergens" [title]="item.allergenInfo">⚠️ {{ item.allergenInfo }}</span>
                          }
                        </div>
                        <span class="item-price">\${{ item.sellingPrice | number:'1.2-2' }}</span>
                      </div>
                    }
                  </div>
                </div>

                <!-- CART ITEMS -->
                <div class="order-cart">
                  <div class="cart-header">
                    <h4>Current Items ({{ activeOrder.items.length }})</h4>
                    @if (hasUnfiredItems()) {
                      <button class="btn btn-danger btn-sm" (click)="fireKot()">
                        🔥 Fire KOT ({{ getUnfiredCount() }})
                      </button>
                    }
                  </div>

                  <div class="cart-items-list">
                    @for (item of activeOrder.items; track item.id) {
                      <div class="cart-item-row" [class.fired]="item.isFiredToKitchen">
                        <div class="cart-item-info">
                          <div class="item-title-row">
                            <span class="cart-item-name">{{ item.itemName }}</span>
                            @if (item.isFiredToKitchen) {
                              <span class="kot-fired-tag">KOT Fired</span>
                            } @else {
                              <span class="unfired-tag">Not Sent</span>
                            }
                          </div>
                          @if (item.specialInstructions) {
                            <span class="special-note">📝 {{ item.specialInstructions }}</span>
                          }
                        </div>

                        <div class="cart-item-qty">
                          @if (!item.isFiredToKitchen) {
                            <button class="qty-btn" (click)="changeQuantity(item, -1)">-</button>
                          }
                          <span class="qty-val">{{ item.quantity }}</span>
                          @if (!item.isFiredToKitchen) {
                            <button class="qty-btn" (click)="changeQuantity(item, 1)">+</button>
                          }
                        </div>

                        <span class="cart-item-price">\${{ item.totalPrice | number:'1.2-2' }}</span>
                      </div>
                    } @empty {
                      <p class="empty-cart-note">Tap menu items above to add to table order.</p>
                    }
                  </div>
                </div>

                <!-- ORDER TOTALS & ACTIONS -->
                <div class="order-checkout-bar">
                  <div class="totals-breakdown">
                    <div class="tot-row">
                      <span>Subtotal:</span>
                      <span>\${{ activeOrder.subTotal | number:'1.2-2' }}</span>
                    </div>
                    <div class="tot-row">
                      <span>Tax:</span>
                      <span>\${{ activeOrder.taxTotal | number:'1.2-2' }}</span>
                    </div>
                    <div class="tot-row grand-total">
                      <span>Grand Total:</span>
                      <span>\${{ activeOrder.grandTotal | number:'1.2-2' }}</span>
                    </div>
                  </div>

                  <div class="drawer-actions-grid">
                    <button class="btn btn-secondary" (click)="openSplitBillModal()">
                      ⚡ Split Bill
                    </button>
                    <button class="btn btn-secondary" (click)="openTransferModal()">
                      ⇄ Transfer
                    </button>
                    <button class="btn btn-success btn-lg" (click)="openSettleModal()">
                      💳 Settle Bill
                    </button>
                  </div>
                </div>
              </div>
            }
          </div>
        }
      </div>

      <!-- CREATE TABLE MODAL -->
      @if (showCreateTableModal()) {
        <div class="modal-overlay" (click)="closeCreateTableModal()">
          <div class="modal-card" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>🪑 Add Dining Table</h2>
              <button class="modal-close" (click)="closeCreateTableModal()">✕</button>
            </div>
            <form (ngSubmit)="saveTable()">
              <div class="modal-body">
                <div class="form-row">
                  <div class="form-group">
                    <label>Table Number / Code *</label>
                    <input type="text" [(ngModel)]="newTable.tableNumber" name="tableNum" required placeholder="e.g. T-12, Bar-3" />
                  </div>
                  <div class="form-group">
                    <label>Seating Capacity *</label>
                    <input type="number" min="1" max="50" [(ngModel)]="newTable.seatingCapacity" name="seats" required />
                  </div>
                </div>

                <div class="form-group">
                  <label>Dining Section *</label>
                  <select [(ngModel)]="newTable.sectionName" name="secName" required>
                    <option value="Main Dining">Main Dining</option>
                    <option value="Patio">Outdoor Patio</option>
                    <option value="Rooftop">Rooftop Lounge</option>
                    <option value="Bar Counter">Bar Counter</option>
                    <option value="VIP Room">Private Dining / VIP</option>
                  </select>
                </div>

                <div class="form-group">
                  <label>Notes / Description</label>
                  <input type="text" [(ngModel)]="newTable.notes" name="notes" placeholder="e.g. Near kitchen, booth seating" />
                </div>
              </div>
              <div class="modal-footer">
                <button type="button" class="btn btn-secondary" (click)="closeCreateTableModal()">Cancel</button>
                <button type="submit" class="btn btn-primary" [disabled]="!newTable.tableNumber">Save Table</button>
              </div>
            </form>
          </div>
        </div>
      }

      <!-- SETTLE BILL MODAL -->
      @if (showSettleModal()) {
        <div class="modal-overlay" (click)="closeSettleModal()">
          <div class="modal-card modal-md" (click)="$event.stopPropagation()">
            <div class="modal-header modal-header-success">
              <h2>💳 Settle Bill & Checkout</h2>
              <button class="modal-close" (click)="closeSettleModal()">✕</button>
            </div>
            <div class="modal-body">
              <div class="settle-summary">
                <div class="settle-row">
                  <span>Subtotal:</span>
                  <b>\${{ activeOrder?.subTotal | number:'1.2-2' }}</b>
                </div>
                <div class="settle-row">
                  <span>Taxes:</span>
                  <b>\${{ activeOrder?.taxTotal | number:'1.2-2' }}</b>
                </div>
                <div class="settle-row">
                  <span>Service Charge (%):</span>
                  <input type="number" min="0" max="30" step="1" [(ngModel)]="settleRequest.serviceChargePercent" class="inline-input" (input)="recalculateSettleTotal()" />
                </div>
                <div class="settle-row">
                  <span>Tip / Gratuity ($):</span>
                  <input type="number" min="0" step="1" [(ngModel)]="settleRequest.tipAmount" class="inline-input" (input)="recalculateSettleTotal()" />
                </div>
                <div class="settle-row total-highlight">
                  <span>Amount Due:</span>
                  <b class="text-success">\${{ settleTotal | number:'1.2-2' }}</b>
                </div>
              </div>

              <div class="form-group">
                <label>Payment Method:</label>
                <select [(ngModel)]="settleRequest.paymentMethod" class="form-control">
                  <option value="CreditCard">Credit / Debit Card</option>
                  <option value="Cash">Cash Counter</option>
                  <option value="DigitalWallet">UPI / Apple Pay / Google Pay</option>
                  <option value="RoomCharge">Hotel Room Charge</option>
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="closeSettleModal()">Cancel</button>
              <button class="btn btn-success" (click)="confirmSettle()">
                ✅ Complete Payment (\${{ settleTotal | number:'1.2-2' }})
              </button>
            </div>
          </div>
        </div>
      }

      <!-- SPLIT BILL MODAL -->
      @if (showSplitModal()) {
        <div class="modal-overlay" (click)="closeSplitModal()">
          <div class="modal-card modal-md" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>⚡ Split Bill</h2>
              <button class="modal-close" (click)="closeSplitModal()">✕</button>
            </div>
            <div class="modal-body">
              <div class="form-group">
                <label>Split Type:</label>
                <div class="radio-row">
                  <label class="radio-label">
                    <input type="radio" [value]="SplitType.SplitEqually" [(ngModel)]="splitRequest.splitType" />
                    Split Equally (By Guest Count)
                  </label>
                  <label class="radio-label">
                    <input type="radio" [value]="SplitType.SplitByItems" [(ngModel)]="splitRequest.splitType" />
                    Split by Items
                  </label>
                </div>
              </div>

              @if (splitRequest.splitType === SplitType.SplitEqually) {
                <div class="form-group">
                  <label>Number of Guests:</label>
                  <input type="number" min="2" max="20" [(ngModel)]="splitRequest.splitEvenGuestCount" />
                  <p class="small text-muted">Each guest pays an equal share of subtotal, taxes, and service charges.</p>
                </div>
              }

              @if (splitResult) {
                <div class="split-results-card">
                  <h4>Split Breakdown:</h4>
                  @for (share of splitResult.shares; track share.shareIndex) {
                    <div class="share-row">
                      <span>Guest {{ share.shareIndex }}:</span>
                      <b>\${{ share.totalAmount | number:'1.2-2' }}</b>
                    </div>
                  }
                </div>
              }
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="closeSplitModal()">Close</button>
              <button class="btn btn-primary" (click)="calculateSplit()">Calculate Split</button>
            </div>
          </div>
        </div>
      }

      <!-- TRANSFER TABLE MODAL -->
      @if (showTransferModal()) {
        <div class="modal-overlay" (click)="closeTransferModal()">
          <div class="modal-card modal-sm" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>⇄ Transfer Table</h2>
              <button class="modal-close" (click)="closeTransferModal()">✕</button>
            </div>
            <div class="modal-body">
              <p>Move current order from <b>{{ selectedTable()?.tableNumber }}</b> to:</p>
              <div class="form-group">
                <label>Target Available Table:</label>
                <select [(ngModel)]="targetTableId">
                  <option value="">-- Choose Target Table --</option>
                  @for (t of availableTables(); track t.id) {
                    <option [value]="t.id">[{{ t.sectionName }}] {{ t.tableNumber }} ({{ t.seatingCapacity }} Seats)</option>
                  }
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="closeTransferModal()">Cancel</button>
              <button class="btn btn-primary" [disabled]="!targetTableId" (click)="confirmTransfer()">Confirm Transfer</button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .floor-plan-container {
      padding: 1.5rem;
      max-width: 1700px;
      margin: 0 auto;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
    }

    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 1rem;
    }

    .module-icon {
      font-size: 2.2rem;
      background: #fef2f2;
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
      gap: 0.75rem;
    }

    .top-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.25rem;
      border-bottom: 2px solid #e2e8f0;
      padding-bottom: 0.5rem;
      flex-wrap: wrap;
      gap: 1rem;
    }

    .section-tabs {
      display: flex;
      gap: 0.5rem;
    }

    .sec-tab {
      background: transparent;
      border: none;
      padding: 0.6rem 1.1rem;
      font-size: 0.9rem;
      font-weight: 600;
      color: #64748b;
      cursor: pointer;
      border-bottom: 3px solid transparent;
      display: flex;
      align-items: center;
      gap: 0.4rem;
      transition: all 0.2s;
    }

    .sec-tab.active {
      color: #dc2626;
      border-bottom-color: #dc2626;
    }

    .sec-count {
      background: #f1f5f9;
      color: #475569;
      padding: 0.1rem 0.45rem;
      border-radius: 999px;
      font-size: 0.75rem;
    }

    .sec-tab.active .sec-count {
      background: #fee2e2;
      color: #dc2626;
    }

    .legend-bar {
      display: flex;
      gap: 1rem;
      align-items: center;
      font-size: 0.8rem;
      color: #475569;
    }

    .legend-item {
      display: flex;
      align-items: center;
      gap: 0.35rem;
    }

    .dot {
      width: 10px;
      height: 10px;
      border-radius: 50%;
    }

    .dot-avail { background: #10b981; }
    .dot-occ { background: #3b82f6; }
    .dot-bill { background: #f59e0b; }
    .dot-clean { background: #94a3b8; }

    /* LAYOUT SPLIT */
    .layout-split {
      display: flex;
      gap: 1.5rem;
      position: relative;
    }

    .tables-grid {
      flex: 1;
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
      gap: 1rem;
      align-content: start;
    }

    .table-card {
      background: white;
      border-radius: 12px;
      padding: 1.25rem;
      border: 2px solid #e2e8f0;
      cursor: pointer;
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
      transition: all 0.2s ease;
      position: relative;
    }

    .table-card:hover {
      transform: translateY(-2px);
      box-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.08);
    }

    .table-card.selected {
      outline: 3px solid #2563eb;
    }

    .table-card.status-available { border-color: #10b981; background: #f0fdf4; }
    .table-card.status-occupied { border-color: #3b82f6; background: #eff6ff; }
    .table-card.status-bill { border-color: #f59e0b; background: #fffbeb; }
    .table-card.status-clean { border-color: #94a3b8; background: #f8fafc; }

    .table-card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .table-num {
      font-size: 1.3rem;
      font-weight: 800;
      color: #0f172a;
    }

    .seat-badge {
      font-size: 0.8rem;
      font-weight: 600;
      background: rgba(0,0,0,0.05);
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      color: #334155;
    }

    .table-card-body {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }

    .table-status-label {
      font-size: 0.85rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.04em;
    }

    .status-available .table-status-label { color: #059669; }
    .status-occupied .table-status-label { color: #2563eb; }
    .status-bill .table-status-label { color: #d97706; }
    .status-clean .table-status-label { color: #64748b; }

    .active-pulse {
      font-size: 0.75rem;
      color: #2563eb;
      font-weight: 600;
    }

    .table-card-footer {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-top: auto;
      padding-top: 0.5rem;
      border-top: 1px dashed rgba(0,0,0,0.1);
    }

    .sec-tag {
      font-size: 0.75rem;
      color: #64748b;
    }

    .btn-clean {
      background: #f1f5f9;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 600;
      cursor: pointer;
      padding: 0.2rem 0.5rem;
    }

    /* POS DRAWER */
    .pos-drawer {
      width: 480px;
      background: white;
      border-radius: 12px;
      border: 1px solid #e2e8f0;
      box-shadow: 0 10px 25px -5px rgba(0, 0, 0, 0.1);
      display: flex;
      flex-direction: column;
      height: calc(100vh - 180px);
      position: sticky;
      top: 1rem;
      overflow: hidden;
    }

    .drawer-header {
      padding: 1rem 1.25rem;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: center;
      background: #f8fafc;
    }

    .drawer-title h3 { margin: 0; font-size: 1.2rem; color: #1e293b; }
    .drawer-subtitle { font-size: 0.8rem; color: #64748b; }

    .btn-close {
      background: transparent;
      border: none;
      font-size: 1.2rem;
      cursor: pointer;
      color: #94a3b8;
    }

    .seating-panel {
      padding: 1.5rem;
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .active-order-view {
      display: flex;
      flex-direction: column;
      flex: 1;
      overflow: hidden;
    }

    .order-meta-bar {
      padding: 0.6rem 1.25rem;
      background: #eff6ff;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid #dbeafe;
    }

    .order-code { font-weight: 700; color: #1e40af; font-size: 0.85rem; }
    .order-status-badge { font-size: 0.75rem; font-weight: 600; background: #dbeafe; color: #1e40af; padding: 0.2rem 0.5rem; border-radius: 4px; }

    .pos-menu-section {
      padding: 0.75rem 1.25rem;
      border-bottom: 1px solid #e2e8f0;
      background: #ffffff;
    }

    .category-chips {
      display: flex;
      gap: 0.4rem;
      overflow-x: auto;
      padding-bottom: 0.5rem;
    }

    .chip-btn {
      background: #f1f5f9;
      border: none;
      padding: 0.35rem 0.75rem;
      border-radius: 999px;
      font-size: 0.75rem;
      font-weight: 600;
      cursor: pointer;
      white-space: nowrap;
      color: #475569;
    }

    .chip-btn.active {
      background: #2563eb;
      color: white;
    }

    .menu-items-scroll {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.5rem;
      max-height: 150px;
      overflow-y: auto;
      margin-top: 0.5rem;
    }

    .menu-item-tile {
      border: 1px solid #e2e8f0;
      padding: 0.5rem;
      border-radius: 6px;
      cursor: pointer;
      display: flex;
      justify-content: space-between;
      align-items: center;
      background: #fafafa;
      transition: all 0.15s;
    }

    .menu-item-tile:hover {
      border-color: #2563eb;
      background: #eff6ff;
    }

    .item-meta {
      display: flex;
      flex-direction: column;
      overflow: hidden;
    }

    .item-name {
      font-weight: 600;
      font-size: 0.8rem;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
      color: #1e293b;
    }

    .item-allergens { font-size: 0.65rem; color: #d97706; }
    .item-price { font-weight: 700; font-size: 0.8rem; color: #0f172a; }

    .order-cart {
      flex: 1;
      padding: 0.75rem 1.25rem;
      overflow-y: auto;
      display: flex;
      flex-direction: column;
    }

    .cart-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 0.5rem;
    }

    .cart-header h4 { margin: 0; font-size: 0.9rem; color: #334155; }

    .cart-items-list {
      display: flex;
      flex-direction: column;
      gap: 0.4rem;
    }

    .cart-item-row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0.5rem;
      border-radius: 6px;
      border: 1px solid #f1f5f9;
      background: #f8fafc;
      gap: 0.5rem;
    }

    .cart-item-row.fired {
      background: #f0fdf4;
      border-color: #bbf7d0;
    }

    .cart-item-info {
      flex: 1;
      display: flex;
      flex-direction: column;
      overflow: hidden;
    }

    .item-title-row {
      display: flex;
      align-items: center;
      gap: 0.4rem;
    }

    .cart-item-name { font-weight: 600; font-size: 0.825rem; color: #1e293b; }
    .kot-fired-tag { font-size: 0.65rem; background: #dcfce7; color: #166534; padding: 0.1rem 0.35rem; border-radius: 4px; font-weight: 600; }
    .unfired-tag { font-size: 0.65rem; background: #fee2e2; color: #991b1b; padding: 0.1rem 0.35rem; border-radius: 4px; font-weight: 600; }
    .special-note { font-size: 0.7rem; color: #64748b; font-style: italic; }

    .cart-item-qty {
      display: flex;
      align-items: center;
      gap: 0.3rem;
    }

    .qty-btn {
      width: 22px;
      height: 22px;
      border-radius: 4px;
      border: 1px solid #cbd5e1;
      background: white;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: 700;
    }

    .qty-val { font-weight: 700; font-size: 0.85rem; min-width: 16px; text-align: center; }
    .cart-item-price { font-weight: 700; font-size: 0.85rem; color: #0f172a; min-width: 50px; text-align: right; }

    .empty-cart-note {
      color: #94a3b8;
      font-size: 0.85rem;
      text-align: center;
      margin: 2rem 0;
    }

    .order-checkout-bar {
      padding: 1rem 1.25rem;
      background: #f8fafc;
      border-top: 1px solid #e2e8f0;
    }

    .totals-breakdown {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
      margin-bottom: 0.75rem;
    }

    .tot-row {
      display: flex;
      justify-content: space-between;
      font-size: 0.8rem;
      color: #64748b;
    }

    .tot-row.grand-total {
      font-size: 1.15rem;
      font-weight: 800;
      color: #0f172a;
      border-top: 1px dashed #cbd5e1;
      padding-top: 0.4rem;
      margin-top: 0.2rem;
    }

    .drawer-actions-grid {
      display: grid;
      grid-template-columns: 1fr 1fr 2fr;
      gap: 0.5rem;
    }

    /* BUTTONS & MODALS */
    .btn {
      padding: 0.5rem 1rem;
      border-radius: 6px;
      font-size: 0.875rem;
      font-weight: 600;
      border: none;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 0.4rem;
      transition: all 0.2s;
    }

    .btn:disabled { opacity: 0.6; cursor: not-allowed; }
    .btn-primary { background: #2563eb; color: white; }
    .btn-primary:hover:not(:disabled) { background: #1d4ed8; }
    .btn-secondary { background: white; border: 1px solid #cbd5e1; color: #334155; }
    .btn-secondary:hover:not(:disabled) { background: #f8fafc; }
    .btn-success { background: #10b981; color: white; }
    .btn-success:hover:not(:disabled) { background: #059669; }
    .btn-danger { background: #ef4444; color: white; }
    .btn-danger:hover:not(:disabled) { background: #dc2626; }
    .btn-block { width: 100%; }
    .btn-sm { padding: 0.25rem 0.5rem; font-size: 0.75rem; }
    .btn-lg { padding: 0.65rem 1rem; font-size: 0.95rem; }

    .modal-overlay {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.6);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 1rem;
    }

    .modal-card {
      background: white;
      border-radius: 12px;
      width: 100%;
      max-width: 520px;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
      overflow: hidden;
    }

    .modal-card.modal-sm { max-width: 420px; }
    .modal-card.modal-md { max-width: 480px; }

    .modal-header {
      padding: 1rem 1.25rem;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .modal-header h2 { margin: 0; font-size: 1.15rem; color: #1e293b; }
    .modal-header-success { background: #f0fdf4; border-bottom-color: #bbf7d0; }

    .modal-body {
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .modal-footer {
      padding: 0.85rem 1.25rem;
      border-top: 1px solid #e2e8f0;
      display: flex;
      justify-content: flex-end;
      gap: 0.5rem;
      background: #f8fafc;
    }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 0.35rem;
    }

    .form-group label {
      font-size: 0.85rem;
      font-weight: 600;
      color: #334155;
    }

    .form-group input, .form-group select, .form-control {
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      font-size: 0.875rem;
    }

    .form-row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.75rem;
    }

    .settle-summary {
      background: #f8fafc;
      padding: 1rem;
      border-radius: 8px;
      border: 1px solid #e2e8f0;
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .settle-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 0.875rem;
    }

    .inline-input {
      width: 80px;
      padding: 0.25rem 0.5rem;
      border: 1px solid #cbd5e1;
      border-radius: 4px;
      text-align: right;
    }

    .total-highlight {
      border-top: 1px dashed #cbd5e1;
      padding-top: 0.5rem;
      font-size: 1.1rem;
      font-weight: 700;
    }

    .radio-row {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .radio-label {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.85rem;
      cursor: pointer;
    }

    .split-results-card {
      background: #f8fafc;
      padding: 0.75rem;
      border-radius: 6px;
      border: 1px solid #e2e8f0;
    }

    .share-row {
      display: flex;
      justify-content: space-between;
      padding: 0.35rem 0;
      font-size: 0.85rem;
      border-bottom: 1px solid #f1f5f9;
    }

    .empty-state {
      grid-column: 1 / -1;
      text-align: center;
      padding: 3rem 1rem;
      color: #94a3b8;
    }

    .empty-icon {
      font-size: 3rem;
      display: block;
      margin-bottom: 0.5rem;
    }
  `]
})
export class FloorPlanPosComponent implements OnInit {
  private readonly restaurantService = inject(RestaurantService);
  private readonly toastService = inject(ToastService);

  readonly TableStatus = TableStatus;
  readonly RestaurantOrderStatus = RestaurantOrderStatus;
  readonly SplitType = SplitType;

  tables = signal<DiningTable[]>([]);
  menuItems = signal<MenuItem[]>([]);
  selectedSection = signal<string>('Main Dining');
  selectedTable = signal<DiningTable | null>(null);
  activeOrder: RestaurantOrder | null = null;
  selectedCategory = signal<string>('All');

  showCreateTableModal = signal<boolean>(false);
  showSettleModal = signal<boolean>(false);
  showSplitModal = signal<boolean>(false);
  showTransferModal = signal<boolean>(false);

  newTable: CreateTableRequest = {
    sectionName: 'Main Dining',
    tableNumber: '',
    seatingCapacity: 4,
    notes: ''
  };

  newOrderGuestCount = 2;
  newOrderCustomerName = '';
  newOrderNotes = '';

  settleRequest: SettleOrderRequest = {
    paymentMethod: 'CreditCard',
    serviceChargePercent: 5,
    tipAmount: 0
  };
  settleTotal = 0;

  splitRequest: SplitBillRequest = {
    splitType: SplitType.SplitEqually,
    splitEvenGuestCount: 2
  };
  splitResult: SplitBillResult | null = null;
  targetTableId = '';

  ngOnInit(): void {
    this.refreshAll();
  }

  refreshAll(): void {
    this.loadTables();
    this.loadMenu();
  }

  loadTables(): void {
    this.restaurantService.getTables().subscribe({
      next: (res) => {
        if (res.data) {
          this.tables.set(res.data);
          if (this.selectedTable()) {
            const current = res.data.find(t => t.id === this.selectedTable()?.id);
            if (current) {
              this.selectedTable.set(current);
              if (current.currentOrderId) {
                this.loadActiveOrder(current.currentOrderId);
              } else {
                this.activeOrder = null;
              }
            }
          }
        }
      },
      error: () => this.toastService.error('Failed to load dining tables')
    });
  }

  loadMenu(): void {
    this.restaurantService.getMenu(undefined, true).subscribe({
      next: (res) => {
        if (res.data) this.menuItems.set(res.data);
      },
      error: () => this.toastService.error('Failed to load menu')
    });
  }

  loadActiveOrder(orderId: string): void {
    this.restaurantService.getOrder(orderId).subscribe({
      next: (res) => {
        if (res.data) this.activeOrder = res.data;
      },
      error: () => this.toastService.error('Failed to load table order')
    });
  }

  sections(): string[] {
    const list = Array.from(new Set(this.tables().map(t => t.sectionName)));
    if (!list.includes('Main Dining')) list.unshift('Main Dining');
    return list;
  }

  selectSection(sec: string): void {
    this.selectedSection.set(sec);
  }

  filteredTables(): DiningTable[] {
    return this.tables().filter(t => t.sectionName === this.selectedSection());
  }

  availableTables(): DiningTable[] {
    return this.tables().filter(t => t.status === TableStatus.Available);
  }

  getTablesCountForSection(sec: string): number {
    return this.tables().filter(t => t.sectionName === sec).length;
  }

  getCountByStatus(status: TableStatus): number {
    return this.tables().filter(t => t.status === status).length;
  }

  menuCategories(): string[] {
    const set = new Set(this.menuItems().map(m => m.category));
    return ['All', ...Array.from(set)];
  }

  selectCategory(cat: string): void {
    this.selectedCategory.set(cat);
  }

  filteredMenuItems(): MenuItem[] {
    if (this.selectedCategory() === 'All') return this.menuItems();
    return this.menuItems().filter(m => m.category === this.selectedCategory());
  }

  onTableClick(table: DiningTable): void {
    this.selectedTable.set(table);
    if (table.currentOrderId) {
      this.loadActiveOrder(table.currentOrderId);
    } else {
      this.activeOrder = null;
      this.newOrderGuestCount = table.seatingCapacity;
      this.newOrderCustomerName = '';
      this.newOrderNotes = '';
    }
  }

  closeDrawer(): void {
    this.selectedTable.set(null);
    this.activeOrder = null;
  }

  seatGuestsAndOpenOrder(table: DiningTable): void {
    this.restaurantService.createOrder({
      orderType: OrderType.DineIn,
      tableId: table.id,
      guestCount: this.newOrderGuestCount,
      customerName: this.newOrderCustomerName || undefined,
      notes: this.newOrderNotes || undefined
    }).subscribe({
      next: (res) => {
        if (res.data) {
          this.toastService.success(`Table ${table.tableNumber} seated`);
          this.activeOrder = res.data;
          this.loadTables();
        }
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to open order')
    });
  }

  addItemToOrder(menuItem: MenuItem): void {
    if (!this.activeOrder) return;
    this.restaurantService.addItem(this.activeOrder.id, {
      menuItemId: menuItem.id,
      quantity: 1
    }).subscribe({
      next: (res) => {
        if (res.data) {
          this.activeOrder = res.data;
          this.toastService.success(`Added ${menuItem.name}`);
        }
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to add item')
    });
  }

  changeQuantity(item: RestaurantOrderItem, delta: number): void {
    if (!this.activeOrder) return;
    const newQty = item.quantity + delta;
    if (newQty <= 0) {
      this.restaurantService.removeItem(this.activeOrder.id, item.id).subscribe({
        next: (res) => { if (res.data) this.activeOrder = res.data; },
        error: (err) => this.toastService.error(err.error?.message || 'Failed to remove item')
      });
    } else {
      this.restaurantService.updateItemQuantity(this.activeOrder.id, item.id, newQty).subscribe({
        next: (res) => { if (res.data) this.activeOrder = res.data; },
        error: (err) => this.toastService.error(err.error?.message || 'Failed to update item')
      });
    }
  }

  hasUnfiredItems(): boolean {
    return !!this.activeOrder?.items.some(i => !i.isFiredToKitchen);
  }

  getUnfiredCount(): number {
    return this.activeOrder?.items.filter(i => !i.isFiredToKitchen).length || 0;
  }

  fireKot(): void {
    if (!this.activeOrder) return;
    this.restaurantService.fireKot(this.activeOrder.id).subscribe({
      next: (res) => {
        this.toastService.success(`Fired ${res.data?.length || 0} KOT ticket(s) to Kitchen!`);
        if (this.activeOrder) {
          this.loadActiveOrder(this.activeOrder.id);
        }
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to fire KOT')
    });
  }

  openCreateTableModal(): void {
    this.newTable = {
      sectionName: this.selectedSection(),
      tableNumber: '',
      seatingCapacity: 4,
      notes: ''
    };
    this.showCreateTableModal.set(true);
  }

  closeCreateTableModal(): void {
    this.showCreateTableModal.set(false);
  }

  saveTable(): void {
    this.restaurantService.createTable(this.newTable).subscribe({
      next: () => {
        this.toastService.success('Table added successfully');
        this.closeCreateTableModal();
        this.loadTables();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to create table')
    });
  }

  markCleaningDone(table: DiningTable, event: Event): void {
    event.stopPropagation();
    this.restaurantService.markCleaningDone(table.id).subscribe({
      next: () => {
        this.toastService.success(`Table ${table.tableNumber} is ready`);
        this.loadTables();
      },
      error: () => this.toastService.error('Failed to update table')
    });
  }

  openSettleModal(): void {
    if (!this.activeOrder) return;
    this.settleRequest = {
      paymentMethod: 'CreditCard',
      serviceChargePercent: 5,
      tipAmount: 0
    };
    this.recalculateSettleTotal();
    this.showSettleModal.set(true);
  }

  closeSettleModal(): void {
    this.showSettleModal.set(false);
  }

  recalculateSettleTotal(): void {
    if (!this.activeOrder) return;
    const sub = this.activeOrder.subTotal;
    const tax = this.activeOrder.taxTotal;
    const svc = sub * ((this.settleRequest.serviceChargePercent || 0) / 100);
    const tip = this.settleRequest.tipAmount || 0;
    this.settleTotal = sub + tax + svc + tip;
  }

  confirmSettle(): void {
    if (!this.activeOrder) return;
    this.restaurantService.settleOrder(this.activeOrder.id, this.settleRequest).subscribe({
      next: () => {
        this.toastService.success('Order settled & paid successfully!');
        this.closeSettleModal();
        this.closeDrawer();
        this.loadTables();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to settle order')
    });
  }

  openSplitBillModal(): void {
    this.splitResult = null;
    this.splitRequest = {
      splitType: SplitType.SplitEqually,
      splitEvenGuestCount: this.activeOrder?.guestCount || 2
    };
    this.showSplitModal.set(true);
  }

  closeSplitModal(): void {
    this.showSplitModal.set(false);
  }

  calculateSplit(): void {
    if (!this.activeOrder) return;
    this.restaurantService.splitBill(this.activeOrder.id, this.splitRequest).subscribe({
      next: (res) => {
        if (res.data) this.splitResult = res.data;
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to split bill')
    });
  }

  openTransferModal(): void {
    this.targetTableId = '';
    this.showTransferModal.set(true);
  }

  closeTransferModal(): void {
    this.showTransferModal.set(false);
  }

  confirmTransfer(): void {
    if (!this.selectedTable() || !this.targetTableId) return;
    this.restaurantService.transferTable(this.selectedTable()!.id, this.targetTableId).subscribe({
      next: () => {
        this.toastService.success('Table transferred successfully');
        this.closeTransferModal();
        this.closeDrawer();
        this.loadTables();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to transfer table')
    });
  }

  getTableStatusClass(status: TableStatus): string {
    switch (status) {
      case TableStatus.Available: return 'status-available';
      case TableStatus.Occupied: return 'status-occupied';
      case TableStatus.BillRequested: return 'status-bill';
      case TableStatus.CleaningRequired: return 'status-clean';
      default: return '';
    }
  }

  getTableStatusText(status: TableStatus): string {
    switch (status) {
      case TableStatus.Available: return 'Available';
      case TableStatus.Occupied: return 'Occupied';
      case TableStatus.BillRequested: return 'Bill Printed';
      case TableStatus.CleaningRequired: return 'Cleaning Req.';
      default: return 'Unknown';
    }
  }

  getOrderStatusText(status: RestaurantOrderStatus): string {
    switch (status) {
      case RestaurantOrderStatus.Open: return 'Draft Open';
      case RestaurantOrderStatus.KitchenSent: return 'In Kitchen';
      case RestaurantOrderStatus.ReadyForBilling: return 'Bill Requested';
      case RestaurantOrderStatus.Billed: return 'Billed';
      case RestaurantOrderStatus.Paid: return 'Paid';
      default: return 'Active';
    }
  }
}
