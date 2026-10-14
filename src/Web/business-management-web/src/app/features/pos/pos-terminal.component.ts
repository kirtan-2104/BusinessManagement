import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PosService } from '../../core/services/pos.service';
import { ToastService } from '../../core/services/toast.service';
import {
  PosRegister,
  PosShift,
  PosProductScan,
  PosPromotion,
  CustomerLoyalty,
  PosPaymentMethod,
  PosTransaction,
  PosZReport,
  ShiftStatus
} from '../../core/models/pos.models';

interface CartLine {
  productId: string;
  code: string;
  name: string;
  unitCode: string;
  unitPrice: number;
  quantity: number;
  discountAmount: number;
  taxRate: number;
  taxAmount: number;
  totalPrice: number;
}

interface PaymentTender {
  method: PosPaymentMethod;
  amount: number;
  referenceNumber?: string;
}

@Component({
  selector: 'app-pos-terminal',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="pos-container">
      <!-- POS TERMINAL TOP BAR -->
      <header class="pos-topbar">
        <div class="topbar-left">
          <div class="brand-badge">
            <span class="brand-icon">🛒</span>
            <div class="brand-info">
              <h2 class="terminal-title">POS Express Counter</h2>
              <span class="terminal-sub">Retail Point of Sale & Fast Barcode Checkout</span>
            </div>
          </div>

          <div class="register-selector" *ngIf="registers().length > 0">
            <label class="badge-label">Terminal:</label>
            <select
              class="terminal-select"
              [ngModel]="selectedRegisterId()"
              (ngModelChange)="onRegisterChange($event)">
              <option *ngFor="let reg of registers()" [value]="reg.id">
                {{ reg.registerCode }} - {{ reg.name }}
              </option>
            </select>
          </div>
        </div>

        <div class="topbar-right">
          <div class="shift-pill" [class.open]="currentShift()?.status === ShiftStatus.Open" [class.closed]="!currentShift() || currentShift()?.status === ShiftStatus.Closed">
            <span class="status-dot"></span>
            <span *ngIf="currentShift() && currentShift()?.status === ShiftStatus.Open">
              Shift Open • <strong>{{ currentShift()?.cashierName }}</strong> (Float: ₹{{ currentShift()?.openingCash | number:'1.2-2' }})
            </span>
            <span *ngIf="!currentShift() || currentShift()?.status !== ShiftStatus.Open">
              Shift Closed
            </span>
          </div>

          <div class="topbar-actions">
            <button
              *ngIf="!currentShift() || currentShift()?.status !== ShiftStatus.Open"
              class="btn btn-primary btn-sm"
              (click)="openShiftModal()">
              <span>⚡ Open Shift</span>
            </button>

            <button
              *ngIf="currentShift() && currentShift()?.status === ShiftStatus.Open"
              class="btn btn-outline btn-sm"
              (click)="openCloseShiftModal()">
              <span>🔒 Close Shift / Z-Report</span>
            </button>

            <button class="btn btn-secondary btn-sm" (click)="resetCart()">
              <span>🔄 Clear Cart</span>
            </button>
          </div>
        </div>
      </header>

      <!-- TERMINAL WORKSPACE (2 COLUMNS) -->
      <div class="pos-workspace">
        
        <!-- LEFT: CATALOG & BARCODE SCANNER -->
        <section class="pos-catalog-panel">
          <!-- Fast Barcode Input -->
          <div class="scanner-card">
            <div class="scanner-input-wrap">
              <span class="scanner-icon">⚡</span>
              <input
                type="text"
                class="scanner-input"
                placeholder="Scan barcode or type product SKU/Code and press Enter..."
                [(ngModel)]="barcodeInput"
                (keydown.enter)="onBarcodeScan()"
                [disabled]="!isShiftActive()"
                autofocus />
              <button class="btn-scan" (click)="onBarcodeScan()" [disabled]="!isShiftActive()">
                <span>Scan / Add</span>
              </button>
            </div>
            <div class="scanner-hint">
              <span>💡 Press Enter after scanning barcode to quickly add item to cart.</span>
            </div>
          </div>

          <!-- Catalog Search & Quick Categories -->
          <div class="catalog-filters">
            <div class="search-box">
              <input
                type="text"
                placeholder="Search products by title or code..."
                [(ngModel)]="searchQuery"
                (input)="onSearchInput()" />
            </div>
            <div class="category-pills">
              <button
                class="cat-pill"
                [class.active]="selectedCategory() === 'ALL'"
                (click)="filterCategory('ALL')">All Products</button>
              <button
                class="cat-pill"
                [class.active]="selectedCategory() === 'GROCERY'"
                (click)="filterCategory('GROCERY')">Groceries</button>
              <button
                class="cat-pill"
                [class.active]="selectedCategory() === 'ESSENTIALS'"
                (click)="filterCategory('ESSENTIALS')">Essentials</button>
              <button
                class="cat-pill"
                [class.active]="selectedCategory() === 'BEVERAGES'"
                (click)="filterCategory('BEVERAGES')">Beverages</button>
            </div>
          </div>

          <!-- Product Touch Grid -->
          <div class="products-grid">
            <div
              *ngFor="let product of filteredProducts()"
              class="product-tile"
              [class.disabled]="!isShiftActive() || product.availableStock <= 0"
              (click)="addProductToCart(product)">
              <div class="tile-header">
                <span class="prod-code">{{ product.code }}</span>
                <span
                  class="stock-badge"
                  [class.in-stock]="product.availableStock > 10"
                  [class.low-stock]="product.availableStock > 0 && product.availableStock <= 10"
                  [class.out-stock]="product.availableStock <= 0">
                  {{ product.availableStock > 0 ? (product.availableStock + ' ' + product.unitCode) : 'Out of Stock' }}
                </span>
              </div>
              <h4 class="prod-title">{{ product.name }}</h4>
              <div class="tile-footer">
                <span class="prod-tax">GST {{ product.taxRate }}%</span>
                <span class="prod-price">₹{{ product.sellingPrice | number:'1.2-2' }}</span>
              </div>
            </div>

            <div *ngIf="filteredProducts().length === 0" class="no-products">
              <span class="empty-icon">📦</span>
              <p>No products found matching your search.</p>
            </div>
          </div>
        </section>

        <!-- RIGHT: CART, LOYALTY & SPLIT PAYMENT TENDER -->
        <section class="pos-cart-panel">
          <!-- Customer Loyalty Bar -->
          <div class="loyalty-card">
            <div class="loyalty-header">
              <span class="loyalty-icon">⭐</span>
              <span class="loyalty-label">Customer Rewards</span>
              <span *ngIf="customerLoyalty()" class="loyalty-points-badge">
                {{ customerLoyalty()?.pointsBalance }} Points
              </span>
            </div>

            <div class="loyalty-input-row" *ngIf="!customerLoyalty()">
              <input
                type="text"
                placeholder="Customer Phone / ID for loyalty..."
                [(ngModel)]="loyaltySearchPhone"
                (keydown.enter)="lookupLoyalty()" />
              <button class="btn btn-outline btn-xs" (click)="lookupLoyalty()">Verify</button>
              <button class="btn btn-secondary btn-xs" (click)="showEnrollModal = true">Enroll</button>
            </div>

            <div class="loyalty-active-row" *ngIf="customerLoyalty()">
              <div class="cust-info">
                <strong>{{ customerLoyalty()?.customerName }}</strong>
                <span class="cust-phone">({{ customerLoyalty()?.phoneNumber }})</span>
              </div>
              <div class="cust-redeem-controls">
                <button
                  class="btn-redeem"
                  [disabled]="(customerLoyalty()?.pointsBalance ?? 0) <= 0 || grandTotal() <= 0"
                  (click)="applyLoyaltyRedemption()">
                  Redeem (Max ₹{{ customerLoyalty()?.pointsBalance }})
                </button>
                <button class="btn-remove-cust" (click)="removeLoyalty()">✕</button>
              </div>
            </div>
          </div>

          <!-- Cart Line Items -->
          <div class="cart-items-container">
            <div class="cart-table-header">
              <span class="col-item">Item</span>
              <span class="col-price">Price</span>
              <span class="col-qty">Qty</span>
              <span class="col-total">Total</span>
              <span class="col-action"></span>
            </div>

            <div class="cart-items-scroll">
              <div *ngFor="let item of cart(); let idx = index" class="cart-row">
                <div class="col-item item-meta">
                  <span class="item-name">{{ item.name }}</span>
                  <span class="item-sku">{{ item.code }}</span>
                </div>
                <div class="col-price">
                  ₹{{ item.unitPrice | number:'1.2-2' }}
                </div>
                <div class="col-qty qty-controls">
                  <button class="qty-btn" (click)="decrementQuantity(idx)">−</button>
                  <span class="qty-display">{{ item.quantity }}</span>
                  <button class="qty-btn" (click)="incrementQuantity(idx)">+</button>
                </div>
                <div class="col-total font-semibold">
                  ₹{{ item.totalPrice | number:'1.2-2' }}
                </div>
                <div class="col-action">
                  <button class="btn-remove" (click)="removeCartItem(idx)" title="Remove item">🗑️</button>
                </div>
              </div>

              <div *ngIf="cart().length === 0" class="empty-cart-state">
                <span class="empty-cart-icon">🛒</span>
                <p>Counter cart is empty.</p>
                <span class="empty-cart-sub">Scan products or tap tiles to begin order.</span>
              </div>
            </div>
          </div>

          <!-- Cart Calculation Summary -->
          <div class="cart-summary-card">
            <div class="summary-line">
              <span>Subtotal:</span>
              <span>₹{{ subTotal() | number:'1.2-2' }}</span>
            </div>

            <!-- Promotion Input -->
            <div class="promo-box">
              <input
                type="text"
                placeholder="Promo Code"
                [(ngModel)]="promoCode"
                [disabled]="promoDiscount() > 0" />
              <button
                *ngIf="promoDiscount() === 0"
                class="btn-apply-promo"
                (click)="applyPromotion()">Apply</button>
              <button
                *ngIf="promoDiscount() > 0"
                class="btn-remove-promo"
                (click)="removePromotion()">Remove</button>
            </div>

            <div class="summary-line discount-text" *ngIf="promoDiscount() > 0">
              <span>Promotion Discount:</span>
              <span>−₹{{ promoDiscount() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-line">
              <span>GST Tax Amount:</span>
              <span>+₹{{ taxAmount() | number:'1.2-2' }}</span>
            </div>

            <div class="summary-line grand-total-row">
              <span class="total-label">Grand Total:</span>
              <span class="total-value">₹{{ grandTotal() | number:'1.2-2' }}</span>
            </div>
          </div>

          <!-- Tender & Split Payment Panel -->
          <div class="tender-panel">
            <div class="tender-header">
              <span class="tender-title">Tender & Split Payment</span>
              <span
                class="balance-indicator"
                [class.settled]="balanceRemaining() <= 0.05"
                [class.due]="balanceRemaining() > 0.05">
                {{ balanceRemaining() <= 0.05 ? 'Fully Tendered ✓' : ('Balance Due: ₹' + (balanceRemaining() | number:'1.2-2')) }}
              </span>
            </div>

            <!-- Quick Cash Shortcuts -->
            <div class="quick-cash-row">
              <button class="quick-cash-btn" (click)="addExactCash()">Exact (₹{{ grandTotal() | number:'1.0-0' }})</button>
              <button class="quick-cash-btn" (click)="addQuickCash(100)">+₹100</button>
              <button class="quick-cash-btn" (click)="addQuickCash(500)">+₹500</button>
              <button class="quick-cash-btn" (click)="addQuickCash(1000)">+₹1000</button>
              <button class="quick-cash-btn" (click)="addQuickCash(2000)">+₹2000</button>
            </div>

            <!-- Payment Methods Multi-Tender Selector -->
            <div class="tender-tabs">
              <button
                class="tender-tab"
                [class.active]="selectedTenderMethod === PosPaymentMethod.Cash"
                (click)="selectedTenderMethod = PosPaymentMethod.Cash">💵 Cash</button>
              <button
                class="tender-tab"
                [class.active]="selectedTenderMethod === PosPaymentMethod.Card"
                (click)="selectedTenderMethod = PosPaymentMethod.Card">💳 Card</button>
              <button
                class="tender-tab"
                [class.active]="selectedTenderMethod === PosPaymentMethod.UPI"
                (click)="selectedTenderMethod = PosPaymentMethod.UPI">📱 UPI QR</button>
              <button
                class="tender-tab"
                [class.active]="selectedTenderMethod === PosPaymentMethod.LoyaltyPoints"
                (click)="selectedTenderMethod = PosPaymentMethod.LoyaltyPoints">⭐ Points</button>
            </div>

            <!-- Tender Input Row -->
            <div class="tender-entry-row">
              <div class="tender-amount-input">
                <span class="currency-prefix">₹</span>
                <input
                  type="number"
                  placeholder="Amount"
                  [(ngModel)]="tenderInputAmount" />
              </div>
              <input
                *ngIf="selectedTenderMethod === PosPaymentMethod.Card || selectedTenderMethod === PosPaymentMethod.UPI"
                type="text"
                placeholder="Auth / UPI Ref #"
                class="tender-ref-input"
                [(ngModel)]="tenderRefInput" />
              <button class="btn-add-tender" (click)="addTenderPayment()">+ Add Payment</button>
            </div>

            <!-- Applied Payments List -->
            <div class="applied-tenders" *ngIf="payments().length > 0">
              <div *ngFor="let p of payments(); let idx = index" class="tender-chip">
                <span>{{ getPaymentMethodLabel(p.method) }}: ₹{{ p.amount | number:'1.2-2' }}</span>
                <span *ngIf="p.referenceNumber" class="tender-chip-ref">({{ p.referenceNumber }})</span>
                <button class="btn-remove-tender" (click)="removeTenderPayment(idx)">✕</button>
              </div>
            </div>

            <!-- Checkout Action Button -->
            <button
              class="btn-checkout"
              [disabled]="!canCheckout()"
              (click)="checkout()">
              <span *ngIf="!isCheckingOut()">⚡ Complete Sale & Print Receipt (₹{{ grandTotal() | number:'1.2-2' }})</span>
              <span *ngIf="isCheckingOut()">Processing Checkout...</span>
            </button>
          </div>
        </section>
      </div>

      <!-- MODAL: OPEN SHIFT -->
      <div class="pos-modal-backdrop" *ngIf="showOpenShiftModal">
        <div class="pos-modal-card">
          <div class="modal-header">
            <h3>⚡ Open POS Cashier Shift</h3>
            <button class="btn-close" (click)="showOpenShiftModal = false">✕</button>
          </div>
          <div class="modal-body">
            <p class="modal-desc">Enter the starting physical float cash in the cash drawer to open the shift.</p>
            <div class="form-group">
              <label>Starting Float Cash (₹)</label>
              <input type="number" class="form-input" [(ngModel)]="openFloatCash" min="0" />
            </div>
            <div class="form-group">
              <label>Shift Notes (Optional)</label>
              <input type="text" class="form-input" [(ngModel)]="openShiftNotes" placeholder="Morning shift / Counter float verified" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="showOpenShiftModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="confirmOpenShift()">Open Shift</button>
          </div>
        </div>
      </div>

      <!-- MODAL: CLOSE SHIFT / Z-REPORT -->
      <div class="pos-modal-backdrop" *ngIf="showCloseShiftModal">
        <div class="pos-modal-card">
          <div class="modal-header">
            <h3>🔒 Close Shift & Z-Report Reconciliation</h3>
            <button class="btn-close" (click)="showCloseShiftModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="shift-summary-grid">
              <div class="summary-stat">
                <span class="stat-label">Opening Float</span>
                <span class="stat-val">₹{{ currentShift()?.openingCash | number:'1.2-2' }}</span>
              </div>
              <div class="summary-stat">
                <span class="stat-label">Cash Sales</span>
                <span class="stat-val">₹{{ currentShift()?.totalCashPayments | number:'1.2-2' }}</span>
              </div>
              <div class="summary-stat">
                <span class="stat-label">Card / UPI / Loyalty</span>
                <span class="stat-val">₹{{ ((currentShift()?.totalCardPayments ?? 0) + (currentShift()?.totalUpiPayments ?? 0) + (currentShift()?.totalLoyaltyRedeemed ?? 0)) | number:'1.2-2' }}</span>
              </div>
              <div class="summary-stat highlight">
                <span class="stat-label">Expected Cash in Drawer</span>
                <span class="stat-val">₹{{ currentShift()?.expectedClosingCash | number:'1.2-2' }}</span>
              </div>
            </div>

            <div class="form-group" style="margin-top: 16px;">
              <label>Physical Cash Counted in Drawer (₹)</label>
              <input
                type="number"
                class="form-input"
                [(ngModel)]="physicalCashCount"
                placeholder="Count physical cash in drawer..." />
            </div>

            <div class="cash-diff-banner" *ngIf="physicalCashCount !== null">
              <span *ngIf="calculateDrawerDifference() === 0" class="text-success">
                ✓ Perfect Match! Drawer cash matches expected amount exactly.
              </span>
              <span *ngIf="calculateDrawerDifference() > 0" class="text-warning">
                ⚠️ Cash Surplus: +₹{{ calculateDrawerDifference() | number:'1.2-2' }} in drawer.
              </span>
              <span *ngIf="calculateDrawerDifference() < 0" class="text-danger">
                ⚠️ Cash Shortage: −₹{{ -calculateDrawerDifference() | number:'1.2-2' }} in drawer.
              </span>
            </div>

            <div class="form-group" style="margin-top: 12px;">
              <label>Closing Notes</label>
              <input type="text" class="form-input" [(ngModel)]="closeShiftNotes" placeholder="Reason for variance, denomination notes..." />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="showCloseShiftModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="confirmCloseShift()">Reconcile & Close Shift</button>
          </div>
        </div>
      </div>

      <!-- MODAL: PRINTABLE RECEIPT -->
      <div class="pos-modal-backdrop" *ngIf="showReceiptModal">
        <div class="pos-receipt-modal">
          <div class="receipt-paper" id="printable-pos-receipt">
            <div class="receipt-header">
              <h2 class="store-name">ENTERPRISE RETAIL STORE</h2>
              <p class="store-sub">GSTIN: 27AABCB1234D1Z2 • Branch Main</p>
              <p class="store-meta">Receipt: {{ lastTransaction()?.receiptNumber }}</p>
              <p class="store-meta">Date: {{ lastTransaction()?.transactionDate | date:'medium' }}</p>
              <p class="store-meta">Cashier: {{ lastTransaction()?.cashierName }} • Terminal: {{ lastTransaction()?.registerCode }}</p>
              <p class="store-meta" *ngIf="lastTransaction()?.customerName">Customer: {{ lastTransaction()?.customerName }}</p>
            </div>

            <hr class="receipt-divider" />

            <div class="receipt-items">
              <div *ngFor="let item of lastTransaction()?.items" class="receipt-item-row">
                <div class="receipt-item-name">
                  <span>{{ item.productName }}</span>
                  <span class="receipt-item-qty">{{ item.quantity }} x ₹{{ item.unitPrice | number:'1.2-2' }}</span>
                </div>
                <div class="receipt-item-amt">₹{{ item.totalPrice | number:'1.2-2' }}</div>
              </div>
            </div>

            <hr class="receipt-divider" />

            <div class="receipt-totals">
              <div class="receipt-total-row">
                <span>Subtotal:</span>
                <span>₹{{ lastTransaction()?.subTotal | number:'1.2-2' }}</span>
              </div>
              <div class="receipt-total-row" *ngIf="(lastTransaction()?.discountAmount ?? 0) > 0">
                <span>Discount:</span>
                <span>−₹{{ lastTransaction()?.discountAmount | number:'1.2-2' }}</span>
              </div>
              <div class="receipt-total-row">
                <span>Tax (GST):</span>
                <span>+₹{{ lastTransaction()?.taxAmount | number:'1.2-2' }}</span>
              </div>
              <div class="receipt-total-row grand">
                <span>GRAND TOTAL:</span>
                <span>₹{{ lastTransaction()?.grandTotal | number:'1.2-2' }}</span>
              </div>
            </div>

            <hr class="receipt-divider" />

            <div class="receipt-payments">
              <div *ngFor="let p of lastTransaction()?.payments" class="receipt-total-row">
                <span>{{ getPaymentMethodLabel(p.paymentMethod) }}:</span>
                <span>₹{{ p.amount | number:'1.2-2' }}</span>
              </div>
            </div>

            <div class="receipt-footer">
              <p>Thank you for shopping with us!</p>
              <p class="barcode-font">{{ lastTransaction()?.receiptNumber }}</p>
            </div>
          </div>

          <div class="receipt-actions">
            <button class="btn btn-outline" (click)="showReceiptModal = false">Close</button>
            <button class="btn btn-primary" (click)="printReceipt()">🖨️ Print Receipt</button>
          </div>
        </div>
      </div>

      <!-- MODAL: ENROLL LOYALTY -->
      <div class="pos-modal-backdrop" *ngIf="showEnrollModal">
        <div class="pos-modal-card">
          <div class="modal-header">
            <h3>⭐ Enroll Customer Loyalty</h3>
            <button class="btn-close" (click)="showEnrollModal = false">✕</button>
          </div>
          <div class="modal-body">
            <div class="form-group">
              <label>Customer Name *</label>
              <input type="text" class="form-input" [(ngModel)]="enrollCustomerName" placeholder="Full Name" />
            </div>
            <div class="form-group">
              <label>Phone Number *</label>
              <input type="text" class="form-input" [(ngModel)]="enrollPhoneNumber" placeholder="10-digit mobile number" />
            </div>
            <div class="form-group">
              <label>Welcome Bonus Points</label>
              <input type="number" class="form-input" [(ngModel)]="enrollInitialPoints" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-outline" (click)="showEnrollModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="confirmEnrollLoyalty()">Enroll Customer</button>
          </div>
        </div>
      </div>

    </div>
  `,
  styles: [`
    .pos-container {
      display: flex;
      flex-direction: column;
      height: calc(100vh - 70px);
      background: #0f172a;
      color: #f8fafc;
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
      overflow: hidden;
    }

    /* TOP BAR */
    .pos-topbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 12px 24px;
      background: #1e293b;
      border-bottom: 1px solid #334155;
    }
    .topbar-left {
      display: flex;
      align-items: center;
      gap: 20px;
    }
    .brand-badge {
      display: flex;
      align-items: center;
      gap: 12px;
    }
    .brand-icon {
      font-size: 26px;
      background: linear-gradient(135deg, #3b82f6, #8b5cf6);
      width: 44px;
      height: 44px;
      display: flex;
      align-items: center;
      justify-content: center;
      border-radius: 10px;
    }
    .terminal-title {
      font-size: 18px;
      font-weight: 700;
      margin: 0;
      color: #ffffff;
    }
    .terminal-sub {
      font-size: 12px;
      color: #94a3b8;
    }
    .register-selector {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .badge-label {
      font-size: 12px;
      color: #94a3b8;
    }
    .terminal-select {
      background: #0f172a;
      color: #f8fafc;
      border: 1px solid #475569;
      padding: 6px 12px;
      border-radius: 6px;
      font-size: 13px;
    }
    .topbar-right {
      display: flex;
      align-items: center;
      gap: 16px;
    }
    .shift-pill {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 6px 14px;
      border-radius: 20px;
      font-size: 13px;
      background: #334155;
    }
    .shift-pill.open {
      background: rgba(16, 185, 129, 0.15);
      color: #34d399;
      border: 1px solid #059669;
    }
    .shift-pill.closed {
      background: rgba(239, 68, 68, 0.15);
      color: #f87171;
      border: 1px solid #dc2626;
    }
    .status-dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: currentColor;
    }
    .topbar-actions {
      display: flex;
      gap: 8px;
    }

    /* WORKSPACE */
    .pos-workspace {
      display: grid;
      grid-template-columns: 1fr 440px;
      flex: 1;
      overflow: hidden;
    }

    /* LEFT CATALOG */
    .pos-catalog-panel {
      display: flex;
      flex-direction: column;
      padding: 16px;
      gap: 14px;
      overflow-y: auto;
      border-right: 1px solid #334155;
    }
    .scanner-card {
      background: #1e293b;
      border: 1px solid #3b82f6;
      border-radius: 10px;
      padding: 12px 16px;
      box-shadow: 0 4px 12px rgba(59, 130, 246, 0.12);
    }
    .scanner-input-wrap {
      display: flex;
      align-items: center;
      gap: 12px;
    }
    .scanner-icon {
      font-size: 22px;
    }
    .scanner-input {
      flex: 1;
      background: #0f172a;
      border: 1px solid #475569;
      color: #ffffff;
      padding: 10px 14px;
      border-radius: 8px;
      font-size: 15px;
      outline: none;
    }
    .scanner-input:focus {
      border-color: #3b82f6;
      box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.3);
    }
    .btn-scan {
      background: #3b82f6;
      color: #ffffff;
      border: none;
      padding: 10px 18px;
      border-radius: 8px;
      font-weight: 600;
      cursor: pointer;
    }
    .scanner-hint {
      margin-top: 6px;
      font-size: 11px;
      color: #94a3b8;
    }

    /* FILTERS */
    .catalog-filters {
      display: flex;
      gap: 12px;
      align-items: center;
    }
    .search-box {
      flex: 1;
    }
    .search-box input {
      width: 100%;
      background: #1e293b;
      border: 1px solid #334155;
      color: #f8fafc;
      padding: 8px 14px;
      border-radius: 8px;
      font-size: 14px;
    }
    .category-pills {
      display: flex;
      gap: 8px;
    }
    .cat-pill {
      background: #1e293b;
      border: 1px solid #334155;
      color: #94a3b8;
      padding: 6px 14px;
      border-radius: 20px;
      font-size: 12px;
      cursor: pointer;
      transition: all 0.2s;
    }
    .cat-pill.active {
      background: #3b82f6;
      color: #ffffff;
      border-color: #3b82f6;
    }

    /* PRODUCT GRID */
    .products-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
      gap: 12px;
      overflow-y: auto;
      flex: 1;
    }
    .product-tile {
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 10px;
      padding: 12px;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      cursor: pointer;
      transition: all 0.2s;
      min-height: 110px;
    }
    .product-tile:hover:not(.disabled) {
      border-color: #3b82f6;
      transform: translateY(-2px);
      box-shadow: 0 4px 12px rgba(0,0,0,0.3);
    }
    .product-tile.disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }
    .tile-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .prod-code {
      font-size: 11px;
      font-weight: 700;
      color: #94a3b8;
    }
    .stock-badge {
      font-size: 10px;
      padding: 2px 6px;
      border-radius: 4px;
      font-weight: 600;
    }
    .stock-badge.in-stock { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .stock-badge.low-stock { background: rgba(245, 158, 11, 0.2); color: #fbbf24; }
    .stock-badge.out-stock { background: rgba(239, 68, 68, 0.2); color: #f87171; }
    .prod-title {
      font-size: 13px;
      font-weight: 600;
      margin: 8px 0;
      color: #f1f5f9;
      line-height: 1.3;
    }
    .tile-footer {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .prod-tax {
      font-size: 10px;
      color: #64748b;
    }
    .prod-price {
      font-size: 15px;
      font-weight: 700;
      color: #38bdf8;
    }
    .no-products {
      grid-column: 1 / -1;
      text-align: center;
      padding: 40px;
      color: #64748b;
    }

    /* RIGHT: CART & TENDER */
    .pos-cart-panel {
      display: flex;
      flex-direction: column;
      background: #182234;
      padding: 14px;
      gap: 10px;
      overflow-y: auto;
    }

    /* LOYALTY CARD */
    .loyalty-card {
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 8px;
      padding: 8px 12px;
    }
    .loyalty-header {
      display: flex;
      align-items: center;
      gap: 6px;
      font-size: 12px;
      font-weight: 600;
      color: #f59e0b;
      margin-bottom: 6px;
    }
    .loyalty-points-badge {
      margin-left: auto;
      background: rgba(245, 158, 11, 0.2);
      color: #fbbf24;
      padding: 2px 8px;
      border-radius: 12px;
      font-size: 11px;
    }
    .loyalty-input-row {
      display: flex;
      gap: 6px;
    }
    .loyalty-input-row input {
      flex: 1;
      background: #0f172a;
      border: 1px solid #334155;
      color: #f8fafc;
      padding: 4px 8px;
      border-radius: 4px;
      font-size: 12px;
    }
    .loyalty-active-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 12px;
    }
    .cust-phone {
      color: #94a3b8;
      font-size: 11px;
      margin-left: 4px;
    }
    .cust-redeem-controls {
      display: flex;
      align-items: center;
      gap: 6px;
    }
    .btn-redeem {
      background: #f59e0b;
      color: #0f172a;
      border: none;
      padding: 3px 8px;
      border-radius: 4px;
      font-size: 11px;
      font-weight: 700;
      cursor: pointer;
    }
    .btn-remove-cust {
      background: transparent;
      border: none;
      color: #94a3b8;
      cursor: pointer;
    }

    /* CART TABLE */
    .cart-items-container {
      flex: 1;
      min-height: 180px;
      display: flex;
      flex-direction: column;
      background: #0f172a;
      border: 1px solid #334155;
      border-radius: 8px;
      overflow: hidden;
    }
    .cart-table-header {
      display: grid;
      grid-template-columns: 1fr 65px 75px 70px 30px;
      padding: 8px 12px;
      background: #1e293b;
      font-size: 11px;
      font-weight: 700;
      color: #94a3b8;
      border-bottom: 1px solid #334155;
    }
    .cart-items-scroll {
      flex: 1;
      overflow-y: auto;
    }
    .cart-row {
      display: grid;
      grid-template-columns: 1fr 65px 75px 70px 30px;
      padding: 8px 12px;
      align-items: center;
      border-bottom: 1px solid #1e293b;
      font-size: 12px;
    }
    .item-meta {
      display: flex;
      flex-direction: column;
    }
    .item-name {
      font-weight: 600;
      color: #f8fafc;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }
    .item-sku {
      font-size: 10px;
      color: #64748b;
    }
    .qty-controls {
      display: flex;
      align-items: center;
      gap: 4px;
    }
    .qty-btn {
      width: 20px;
      height: 20px;
      border-radius: 4px;
      background: #334155;
      color: #ffffff;
      border: none;
      font-weight: 700;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .qty-display {
      font-weight: 600;
      min-width: 16px;
      text-align: center;
    }
    .btn-remove {
      background: transparent;
      border: none;
      cursor: pointer;
      font-size: 12px;
      opacity: 0.6;
    }
    .btn-remove:hover { opacity: 1; }
    .empty-cart-state {
      text-align: center;
      padding: 40px 20px;
      color: #64748b;
    }
    .empty-cart-icon {
      font-size: 36px;
      margin-bottom: 8px;
      display: block;
    }

    /* SUMMARY */
    .cart-summary-card {
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 8px;
      padding: 10px 14px;
      font-size: 12px;
    }
    .summary-line {
      display: flex;
      justify-content: space-between;
      margin-bottom: 6px;
      color: #94a3b8;
    }
    .discount-text { color: #f87171; }
    .promo-box {
      display: flex;
      gap: 6px;
      margin: 6px 0;
    }
    .promo-box input {
      flex: 1;
      background: #0f172a;
      border: 1px solid #334155;
      color: #f8fafc;
      padding: 4px 8px;
      border-radius: 4px;
      font-size: 11px;
    }
    .btn-apply-promo, .btn-remove-promo {
      padding: 4px 8px;
      border-radius: 4px;
      border: none;
      font-size: 11px;
      font-weight: 600;
      cursor: pointer;
    }
    .btn-apply-promo { background: #3b82f6; color: #fff; }
    .btn-remove-promo { background: #ef4444; color: #fff; }
    .grand-total-row {
      margin-top: 8px;
      padding-top: 8px;
      border-top: 1px solid #334155;
      align-items: center;
    }
    .total-label {
      font-size: 14px;
      font-weight: 700;
      color: #ffffff;
    }
    .total-value {
      font-size: 20px;
      font-weight: 800;
      color: #38bdf8;
    }

    /* TENDER PANEL */
    .tender-panel {
      background: #1e293b;
      border: 1px solid #334155;
      border-radius: 8px;
      padding: 12px;
    }
    .tender-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 8px;
    }
    .tender-title {
      font-size: 13px;
      font-weight: 700;
      color: #f8fafc;
    }
    .balance-indicator {
      font-size: 11px;
      font-weight: 700;
      padding: 2px 8px;
      border-radius: 10px;
    }
    .balance-indicator.settled { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .balance-indicator.due { background: rgba(239, 68, 68, 0.2); color: #f87171; }
    .quick-cash-row {
      display: grid;
      grid-template-columns: repeat(5, 1fr);
      gap: 6px;
      margin-bottom: 8px;
    }
    .quick-cash-btn {
      background: #334155;
      border: 1px solid #475569;
      color: #e2e8f0;
      border-radius: 6px;
      padding: 6px 2px;
      font-size: 11px;
      font-weight: 600;
      cursor: pointer;
    }
    .quick-cash-btn:hover { background: #475569; }
    .tender-tabs {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 6px;
      margin-bottom: 8px;
    }
    .tender-tab {
      background: #0f172a;
      border: 1px solid #334155;
      color: #94a3b8;
      padding: 6px;
      border-radius: 6px;
      font-size: 11px;
      font-weight: 600;
      cursor: pointer;
    }
    .tender-tab.active {
      background: #2563eb;
      color: #ffffff;
      border-color: #3b82f6;
    }
    .tender-entry-row {
      display: flex;
      gap: 6px;
      margin-bottom: 8px;
    }
    .tender-amount-input {
      display: flex;
      align-items: center;
      background: #0f172a;
      border: 1px solid #334155;
      border-radius: 6px;
      padding: 0 8px;
      flex: 1;
    }
    .currency-prefix { color: #94a3b8; font-size: 13px; }
    .tender-amount-input input {
      background: transparent;
      border: none;
      color: #f8fafc;
      padding: 6px 4px;
      width: 100%;
      outline: none;
      font-size: 13px;
    }
    .tender-ref-input {
      background: #0f172a;
      border: 1px solid #334155;
      color: #f8fafc;
      padding: 6px 8px;
      border-radius: 6px;
      width: 110px;
      font-size: 11px;
    }
    .btn-add-tender {
      background: #059669;
      color: #ffffff;
      border: none;
      padding: 6px 12px;
      border-radius: 6px;
      font-size: 11px;
      font-weight: 600;
      cursor: pointer;
    }
    .applied-tenders {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
      margin-bottom: 10px;
    }
    .tender-chip {
      background: #334155;
      color: #f8fafc;
      padding: 4px 8px;
      border-radius: 12px;
      font-size: 11px;
      display: flex;
      align-items: center;
      gap: 6px;
    }
    .tender-chip-ref { color: #94a3b8; font-size: 10px; }
    .btn-remove-tender {
      background: transparent;
      border: none;
      color: #f87171;
      cursor: pointer;
      font-size: 10px;
    }
    .btn-checkout {
      width: 100%;
      background: linear-gradient(135deg, #2563eb, #1d4ed8);
      color: #ffffff;
      border: none;
      padding: 12px;
      border-radius: 8px;
      font-size: 14px;
      font-weight: 700;
      cursor: pointer;
      box-shadow: 0 4px 12px rgba(37, 99, 235, 0.3);
      transition: all 0.2s;
    }
    .btn-checkout:hover:not(:disabled) {
      background: linear-gradient(135deg, #1d4ed8, #1e40af);
      transform: translateY(-1px);
    }
    .btn-checkout:disabled {
      background: #334155;
      color: #64748b;
      cursor: not-allowed;
      box-shadow: none;
    }

    /* MODALS */
    .pos-modal-backdrop {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      background: rgba(0, 0, 0, 0.7);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
    }
    .pos-modal-card {
      background: #1e293b;
      border: 1px solid #475569;
      border-radius: 12px;
      width: 460px;
      max-width: 90vw;
      padding: 20px;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.5);
    }
    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 12px;
    }
    .modal-header h3 {
      font-size: 16px;
      font-weight: 700;
      margin: 0;
      color: #ffffff;
    }
    .btn-close {
      background: transparent;
      border: none;
      color: #94a3b8;
      font-size: 16px;
      cursor: pointer;
    }
    .modal-desc {
      font-size: 13px;
      color: #94a3b8;
      margin-bottom: 16px;
    }
    .form-group {
      margin-bottom: 12px;
    }
    .form-group label {
      display: block;
      font-size: 12px;
      font-weight: 600;
      color: #cbd5e1;
      margin-bottom: 4px;
    }
    .form-input {
      width: 100%;
      background: #0f172a;
      border: 1px solid #475569;
      color: #f8fafc;
      padding: 8px 12px;
      border-radius: 6px;
      font-size: 14px;
    }
    .modal-footer {
      display: flex;
      justify-content: flex-end;
      gap: 8px;
      margin-top: 20px;
    }
    .shift-summary-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 10px;
    }
    .summary-stat {
      background: #0f172a;
      padding: 8px 12px;
      border-radius: 6px;
      border: 1px solid #334155;
    }
    .summary-stat.highlight {
      grid-column: 1 / -1;
      border-color: #38bdf8;
    }
    .stat-label {
      font-size: 11px;
      color: #94a3b8;
      display: block;
    }
    .stat-val {
      font-size: 15px;
      font-weight: 700;
      color: #ffffff;
    }
    .cash-diff-banner {
      background: #0f172a;
      padding: 10px;
      border-radius: 6px;
      font-size: 12px;
      font-weight: 600;
      margin-top: 10px;
      text-align: center;
    }
    .text-success { color: #34d399; }
    .text-warning { color: #fbbf24; }
    .text-danger { color: #f87171; }

    /* RECEIPT MODAL */
    .pos-receipt-modal {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }
    .receipt-paper {
      background: #ffffff;
      color: #111827;
      width: 320px;
      padding: 20px 16px;
      font-family: 'Courier New', Courier, monospace;
      font-size: 12px;
      border-radius: 4px;
      box-shadow: 0 4px 20px rgba(0,0,0,0.5);
    }
    .receipt-header {
      text-align: center;
    }
    .store-name {
      font-size: 15px;
      font-weight: 800;
      margin: 0 0 4px 0;
    }
    .store-sub {
      font-size: 10px;
      color: #4b5563;
      margin: 0 0 6px 0;
    }
    .store-meta {
      font-size: 10px;
      color: #4b5563;
      margin: 2px 0;
    }
    .receipt-divider {
      border: none;
      border-top: 1px dashed #9ca3af;
      margin: 10px 0;
    }
    .receipt-item-row {
      display: flex;
      justify-content: space-between;
      margin-bottom: 6px;
    }
    .receipt-item-name {
      display: flex;
      flex-direction: column;
    }
    .receipt-item-qty {
      font-size: 10px;
      color: #6b7280;
    }
    .receipt-totals, .receipt-payments {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .receipt-total-row {
      display: flex;
      justify-content: space-between;
    }
    .receipt-total-row.grand {
      font-weight: 800;
      font-size: 14px;
      margin-top: 4px;
    }
    .receipt-footer {
      text-align: center;
      margin-top: 14px;
      font-size: 11px;
    }
    .barcode-font {
      letter-spacing: 4px;
      font-weight: 700;
      margin-top: 4px;
    }
    .receipt-actions {
      display: flex;
      justify-content: center;
      gap: 8px;
    }

    /* BUTTONS */
    .btn {
      padding: 8px 14px;
      border-radius: 6px;
      font-size: 13px;
      font-weight: 600;
      cursor: pointer;
      border: none;
    }
    .btn-sm { padding: 6px 12px; font-size: 12px; }
    .btn-xs { padding: 4px 8px; font-size: 11px; }
    .btn-primary { background: #3b82f6; color: #ffffff; }
    .btn-secondary { background: #334155; color: #ffffff; }
    .btn-outline { background: transparent; border: 1px solid #475569; color: #cbd5e1; }
  `]
})
export class PosTerminalComponent implements OnInit {
  private readonly posService = inject(PosService);
  private readonly toast = inject(ToastService);

  readonly ShiftStatus = ShiftStatus;
  readonly PosPaymentMethod = PosPaymentMethod;

  // State Signals
  registers = signal<PosRegister[]>([]);
  selectedRegisterId = signal<string>('');
  currentShift = signal<PosShift | null>(null);

  // Catalog & Search
  products = signal<PosProductScan[]>([]);
  searchQuery = '';
  selectedCategory = signal<string>('ALL');
  barcodeInput = '';

  // Cart
  cart = signal<CartLine[]>([]);
  subTotal = signal<number>(0);
  taxAmount = signal<number>(0);
  promoDiscount = signal<number>(0);
  grandTotal = signal<number>(0);
  promoCode = '';

  // Loyalty
  loyaltySearchPhone = '';
  customerLoyalty = signal<CustomerLoyalty | null>(null);
  showEnrollModal = false;
  enrollCustomerName = '';
  enrollPhoneNumber = '';
  enrollInitialPoints = 10;

  // Tender & Split Payments
  selectedTenderMethod = PosPaymentMethod.Cash;
  tenderInputAmount: number | null = null;
  tenderRefInput = '';
  payments = signal<PaymentTender[]>([]);
  isCheckingOut = signal<boolean>(false);

  // Modals
  showOpenShiftModal = false;
  openFloatCash = 500;
  openShiftNotes = '';

  showCloseShiftModal = false;
  physicalCashCount: number | null = null;
  closeShiftNotes = '';

  showReceiptModal = false;
  lastTransaction = signal<PosTransaction | null>(null);
  lastZReport = signal<PosZReport | null>(null);

  ngOnInit(): void {
    this.loadRegisters();
  }

  isShiftActive(): boolean {
    return this.currentShift()?.status === ShiftStatus.Open;
  }

  loadRegisters(): void {
    this.posService.getRegisters().subscribe({
      next: res => {
        if (res.success && res.data.length > 0) {
          this.registers.set(res.data);
          this.selectedRegisterId.set(res.data[0].id);
          this.checkCurrentShift(res.data[0].id);
          this.loadCatalog(res.data[0].defaultWarehouseId);
        } else {
          // If no registers exist yet, create a default one for seamless setup
          this.posService.createRegister({
            branchId: '00000000-0000-0000-0000-000000000001',
            registerCode: 'REG-01',
            name: 'Front Counter 1',
            defaultWarehouseId: '00000000-0000-0000-0000-000000000001'
          }).subscribe({
            next: regRes => {
              if (regRes.success && regRes.data) {
                this.registers.set([regRes.data]);
                this.selectedRegisterId.set(regRes.data.id);
                this.checkCurrentShift(regRes.data.id);
                this.loadCatalog(regRes.data.defaultWarehouseId);
              }
            }
          });
        }
      }
    });
  }

  onRegisterChange(regId: string): void {
    this.selectedRegisterId.set(regId);
    this.checkCurrentShift(regId);
    const reg = this.registers().find(r => r.id === regId);
    if (reg) {
      this.loadCatalog(reg.defaultWarehouseId);
    }
  }

  checkCurrentShift(registerId: string): void {
    this.posService.getCurrentShift(registerId).subscribe({
      next: res => {
        this.currentShift.set(res.data);
      }
    });
  }

  loadCatalog(warehouseId: string): void {
    this.posService.searchProducts('', warehouseId, 50).subscribe({
      next: res => {
        if (res.success) {
          this.products.set(res.data);
        }
      }
    });
  }

  filteredProducts(): PosProductScan[] {
    let prods = this.products();
    if (this.searchQuery.trim()) {
      const q = this.searchQuery.trim().toLowerCase();
      prods = prods.filter(p => p.name.toLowerCase().includes(q) || p.code.toLowerCase().includes(q));
    }
    return prods;
  }

  filterCategory(cat: string): void {
    this.selectedCategory.set(cat);
  }

  onSearchInput(): void {
    // Handled by filteredProducts()
  }

  onBarcodeScan(): void {
    if (!this.barcodeInput.trim()) return;
    const term = this.barcodeInput.trim();
    const reg = this.registers().find(r => r.id === this.selectedRegisterId());
    const warehouseId = reg?.defaultWarehouseId ?? '00000000-0000-0000-0000-000000000001';

    this.posService.scanProduct(term, warehouseId).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.addProductToCart(res.data);
          this.barcodeInput = '';
          this.toast.showSuccess(`Scanned: ${res.data.name}`);
        } else {
          this.toast.showError(`Product not found for barcode: ${term}`);
        }
      },
      error: () => this.toast.showError(`Barcode scan failed for: ${term}`)
    });
  }

  addProductToCart(product: PosProductScan): void {
    if (!this.isShiftActive()) {
      this.toast.showError('Please open a shift before adding items to cart.');
      return;
    }

    const currentCart = [...this.cart()];
    const existingIdx = currentCart.findIndex(i => i.productId === product.productId);

    if (existingIdx >= 0) {
      currentCart[existingIdx].quantity++;
      this.recalculateLine(currentCart[existingIdx]);
    } else {
      const newLine: CartLine = {
        productId: product.productId,
        code: product.code,
        name: product.name,
        unitCode: product.unitCode,
        unitPrice: product.sellingPrice,
        quantity: 1,
        discountAmount: 0,
        taxRate: product.taxRate,
        taxAmount: 0,
        totalPrice: 0
      };
      this.recalculateLine(newLine);
      currentCart.push(newLine);
    }

    this.cart.set(currentCart);
    this.recalculateCartTotals();
  }

  incrementQuantity(idx: number): void {
    const currentCart = [...this.cart()];
    currentCart[idx].quantity++;
    this.recalculateLine(currentCart[idx]);
    this.cart.set(currentCart);
    this.recalculateCartTotals();
  }

  decrementQuantity(idx: number): void {
    const currentCart = [...this.cart()];
    if (currentCart[idx].quantity > 1) {
      currentCart[idx].quantity--;
      this.recalculateLine(currentCart[idx]);
      this.cart.set(currentCart);
      this.recalculateCartTotals();
    } else {
      this.removeCartItem(idx);
    }
  }

  removeCartItem(idx: number): void {
    const currentCart = [...this.cart()];
    currentCart.splice(idx, 1);
    this.cart.set(currentCart);
    this.recalculateCartTotals();
  }

  private recalculateLine(line: CartLine): void {
    const sub = line.unitPrice * line.quantity;
    const taxable = Math.max(0, sub - line.discountAmount);
    line.taxAmount = Math.round(taxable * (line.taxRate / 100) * 100) / 100;
    line.totalPrice = taxable + line.taxAmount;
  }

  recalculateCartTotals(): void {
    const c = this.cart();
    const sub = c.reduce((acc, i) => acc + (i.unitPrice * i.quantity), 0);
    const tax = c.reduce((acc, i) => acc + i.taxAmount, 0);
    const disc = this.promoDiscount();
    const grand = Math.max(0, Math.round((sub - disc + tax) * 100) / 100);

    this.subTotal.set(sub);
    this.taxAmount.set(tax);
    this.grandTotal.set(grand);

    // Auto set tender amount to remaining balance if empty
    if (this.payments().length === 0) {
      this.tenderInputAmount = grand;
    }
  }

  resetCart(): void {
    this.cart.set([]);
    this.subTotal.set(0);
    this.taxAmount.set(0);
    this.promoDiscount.set(0);
    this.grandTotal.set(0);
    this.promoCode = '';
    this.payments.set([]);
    this.customerLoyalty.set(null);
    this.tenderInputAmount = null;
  }

  // PROMOTIONS
  applyPromotion(): void {
    if (!this.promoCode.trim()) return;
    this.posService.getPromotions().subscribe({
      next: res => {
        if (res.success && res.data) {
          const promo = res.data.find(p => p.promoCode.toUpperCase() === this.promoCode.trim().toUpperCase());
          if (promo) {
            let discount = 0;
            if (promo.promotionType === 1) { // percentage
              discount = Math.round(this.subTotal() * (promo.discountValue / 100) * 100) / 100;
            } else {
              discount = promo.discountValue;
            }
            this.promoDiscount.set(discount);
            this.recalculateCartTotals();
            this.toast.showSuccess(`Applied Promo '${promo.promoCode}': ₹${discount} off!`);
          } else {
            this.toast.showError('Invalid or expired promo code.');
          }
        }
      }
    });
  }

  removePromotion(): void {
    this.promoDiscount.set(0);
    this.promoCode = '';
    this.recalculateCartTotals();
  }

  // LOYALTY
  lookupLoyalty(): void {
    if (!this.loyaltySearchPhone.trim()) return;
    this.posService.getLoyalty(this.loyaltySearchPhone.trim()).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.customerLoyalty.set(res.data);
          this.toast.showSuccess(`Loyalty customer verified: ${res.data.customerName}`);
        } else {
          this.toast.showError('No loyalty account found for this phone number.');
        }
      }
    });
  }

  applyLoyaltyRedemption(): void {
    const cust = this.customerLoyalty();
    if (!cust || cust.pointsBalance <= 0) return;

    const maxRedeem = Math.min(cust.pointsBalance, this.balanceRemaining());
    if (maxRedeem <= 0) return;

    this.payments.update(p => [...p, {
      method: PosPaymentMethod.LoyaltyPoints,
      amount: maxRedeem,
      referenceNumber: `Points: ${maxRedeem}`
    }]);

    this.toast.showSuccess(`Redeemed ${maxRedeem} loyalty points!`);
  }

  removeLoyalty(): void {
    this.customerLoyalty.set(null);
    this.loyaltySearchPhone = '';
    this.payments.update(p => p.filter(item => item.method !== PosPaymentMethod.LoyaltyPoints));
  }

  confirmEnrollLoyalty(): void {
    if (!this.enrollCustomerName || !this.enrollPhoneNumber) {
      this.toast.showError('Name and phone number are required.');
      return;
    }

    this.posService.enrollLoyalty({
      customerId: '00000000-0000-0000-0000-' + Math.floor(100000000000 + Math.random() * 900000000000),
      customerName: this.enrollCustomerName,
      phoneNumber: this.enrollPhoneNumber,
      initialPoints: this.enrollInitialPoints
    }).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.customerLoyalty.set(res.data);
          this.showEnrollModal = false;
          this.toast.showSuccess(`Enrolled ${res.data.customerName} in rewards program!`);
        }
      }
    });
  }

  // TENDER & SPLIT PAYMENTS
  balanceRemaining(): number {
    const totalTendered = this.payments().reduce((acc, p) => acc + p.amount, 0);
    return Math.max(0, Math.round((this.grandTotal() - totalTendered) * 100) / 100);
  }

  addExactCash(): void {
    const bal = this.balanceRemaining();
    if (bal <= 0) return;
    this.payments.update(p => [...p, { method: PosPaymentMethod.Cash, amount: bal }]);
  }

  addQuickCash(increment: number): void {
    const current = this.tenderInputAmount ?? 0;
    this.tenderInputAmount = current + increment;
  }

  addTenderPayment(): void {
    const amt = this.tenderInputAmount;
    if (!amt || amt <= 0) {
      this.toast.showError('Please enter a valid tender amount.');
      return;
    }

    this.payments.update(p => [...p, {
      method: this.selectedTenderMethod,
      amount: amt,
      referenceNumber: this.tenderRefInput ? this.tenderRefInput.trim() : undefined
    }]);

    this.tenderInputAmount = null;
    this.tenderRefInput = '';
  }

  removeTenderPayment(idx: number): void {
    const current = [...this.payments()];
    current.splice(idx, 1);
    this.payments.set(current);
  }

  getPaymentMethodLabel(method: PosPaymentMethod): string {
    switch (method) {
      case PosPaymentMethod.Cash: return '💵 Cash';
      case PosPaymentMethod.Card: return '💳 Card';
      case PosPaymentMethod.UPI: return '📱 UPI';
      case PosPaymentMethod.LoyaltyPoints: return '⭐ Loyalty';
      default: return 'Other';
    }
  }

  canCheckout(): boolean {
    return this.isShiftActive() &&
      this.cart().length > 0 &&
      this.balanceRemaining() <= 0.05 &&
      !this.isCheckingOut();
  }

  checkout(): void {
    if (!this.canCheckout()) return;

    this.isCheckingOut.set(true);
    const shift = this.currentShift();

    this.posService.checkout({
      shiftId: shift!.id,
      customerId: this.customerLoyalty()?.customerId,
      customerName: this.customerLoyalty()?.customerName ?? 'Walk-in Customer',
      customerPhone: this.customerLoyalty()?.phoneNumber,
      promoCode: this.promoDiscount() > 0 ? this.promoCode : undefined,
      items: this.cart().map(i => ({
        productId: i.productId,
        quantity: i.quantity,
        unitPrice: i.unitPrice,
        discountAmount: i.discountAmount
      })),
      payments: this.payments().map(p => ({
        paymentMethod: p.method,
        amount: p.amount,
        referenceNumber: p.referenceNumber
      })),
      notes: 'Counter Checkout'
    }).subscribe({
      next: res => {
        this.isCheckingOut.set(false);
        if (res.success && res.data) {
          this.lastTransaction.set(res.data);
          this.showReceiptModal = true;
          this.toast.showSuccess(`Transaction Completed: ${res.data.receiptNumber}`);
          this.resetCart();
          // Update shift totals
          this.checkCurrentShift(this.selectedRegisterId());
        }
      },
      error: err => {
        this.isCheckingOut.set(false);
        this.toast.showError(err.error?.message || 'Checkout failed. Please check payment tenders.');
      }
    });
  }

  printReceipt(): void {
    window.print();
  }

  // SHIFT MANAGEMENT
  openShiftModal(): void {
    this.showOpenShiftModal = true;
  }

  confirmOpenShift(): void {
    const regId = this.selectedRegisterId();
    if (!regId) return;

    this.posService.openShift({
      registerId: regId,
      openingCash: this.openFloatCash,
      notes: this.openShiftNotes
    }).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.currentShift.set(res.data);
          this.showOpenShiftModal = false;
          this.toast.showSuccess(`Shift Opened with ₹${res.data.openingCash} float!`);
        }
      },
      error: err => this.toast.showError(err.error?.message || 'Failed to open shift.')
    });
  }

  openCloseShiftModal(): void {
    this.physicalCashCount = this.currentShift()?.expectedClosingCash ?? 0;
    this.showCloseShiftModal = true;
  }

  calculateDrawerDifference(): number {
    if (this.physicalCashCount === null) return 0;
    const expected = this.currentShift()?.expectedClosingCash ?? 0;
    return this.physicalCashCount - expected;
  }

  confirmCloseShift(): void {
    const shift = this.currentShift();
    if (!shift || this.physicalCashCount === null) return;

    this.posService.closeShift({
      shiftId: shift.id,
      physicalCashCount: this.physicalCashCount,
      notes: this.closeShiftNotes
    }).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.currentShift.set(null);
          this.showCloseShiftModal = false;
          this.toast.showSuccess(`Shift Closed! Cash Difference: ₹${res.data.cashDifference}`);
        }
      },
      error: err => this.toast.showError(err.error?.message || 'Failed to close shift.')
    });
  }
}
