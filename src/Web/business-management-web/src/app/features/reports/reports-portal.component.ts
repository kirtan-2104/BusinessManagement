import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ReportsService } from '../../core/services/reports.service';
import {
  StockValuationReport,
  SalesReport,
  PurchaseReport,
  ConsolidatedAgingReport,
  StatutoryTaxReport
} from '../../core/models/reports.models';

type ReportTab = 'stock' | 'sales' | 'purchases' | 'aging' | 'tax';

@Component({
  selector: 'app-reports-portal',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="reports-page">
      <!-- Header -->
      <div class="portal-header glass-panel">
        <div>
          <span class="badge badge-primary">Intelligence & Statutory Analytics</span>
          <h1 class="portal-title">Reports & Analytics Portal</h1>
          <p class="portal-subtitle">
            Enterprise reporting engine covering real-time inventory position, profitability, cash cycle aging, and GST reconciliation.
          </p>
        </div>
        <div class="header-actions">
          <button (click)="exportToCsv()" class="btn btn-secondary" id="btn-export-csv">
            📥 Export Current View (CSV)
          </button>
          <button (click)="printReport()" class="btn btn-outline" id="btn-print-report">
            🖨️ Print
          </button>
        </div>
      </div>

      <!-- Navigation Tabs -->
      <div class="tabs-bar glass-panel">
        <button 
          class="tab-btn" 
          [class.active]="activeTab() === 'stock'" 
          (click)="switchTab('stock')"
          id="tab-stock">
          📦 Stock Valuation
        </button>
        <button 
          class="tab-btn" 
          [class.active]="activeTab() === 'sales'" 
          (click)="switchTab('sales')"
          id="tab-sales">
          📈 Sales & Margins
        </button>
        <button 
          class="tab-btn" 
          [class.active]="activeTab() === 'purchases'" 
          (click)="switchTab('purchases')"
          id="tab-purchases">
          🛒 Procurement Spend
        </button>
        <button 
          class="tab-btn" 
          [class.active]="activeTab() === 'aging'" 
          (click)="switchTab('aging')"
          id="tab-aging">
          ⏳ Receivables & Payables Aging
        </button>
        <button 
          class="tab-btn" 
          [class.active]="activeTab() === 'tax'" 
          (click)="switchTab('tax')"
          id="tab-tax">
          🏛️ Statutory GST Summary
        </button>
      </div>

      <!-- Loading / Error States -->
      @if (loading()) {
        <div class="loading-state glass-panel">
          <div class="spinner"></div>
          <p>Generating report dataset and computing server-side aggregations...</p>
        </div>
      } @else if (error()) {
        <div class="error-banner glass-panel">
          <span>⚠️ {{ error() }}</span>
          <button (click)="refreshCurrentTab()" class="btn btn-sm btn-secondary">Retry</button>
        </div>
      } @else {

        <!-- ================= TAB 1: STOCK VALUATION ================= -->
        @if (activeTab() === 'stock' && stockReport(); as sr) {
          <div class="tab-content">
            <!-- Filter Controls -->
            <div class="filter-card glass-panel">
              <label class="checkbox-label">
                <input type="checkbox" [(ngModel)]="stockLowOnly" (change)="loadStockReport()" />
                <span>Show Low Stock & Out-of-Stock Items Only</span>
              </label>
              <button (click)="loadStockReport()" class="btn btn-sm btn-primary">Refresh Stock</button>
            </div>

            <!-- Summary KPI Bar -->
            <div class="summary-kpis">
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Unique Products</span>
                <span class="mini-value">{{ sr.totalUniqueProducts }}</span>
              </div>
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Total Stock Quantity</span>
                <span class="mini-value">{{ sr.totalQuantity | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel highlight-cyan">
                <span class="mini-label">Total Stock Valuation</span>
                <span class="mini-value">₹{{ sr.totalValuation | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel" [class.highlight-amber]="sr.lowStockCount > 0">
                <span class="mini-label">Low Stock Alerts</span>
                <span class="mini-value">{{ sr.lowStockCount }} Items</span>
              </div>
              <div class="kpi-mini glass-panel" [class.highlight-red]="sr.outOfStockCount > 0">
                <span class="mini-label">Out of Stock</span>
                <span class="mini-value">{{ sr.outOfStockCount }} Items</span>
              </div>
            </div>

            <!-- Table -->
            <div class="table-card glass-panel">
              <div class="table-responsive">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>Product Code</th>
                      <th>Product Name</th>
                      <th>Category</th>
                      <th>On-Hand Stock</th>
                      <th>Unit</th>
                      <th>Avg Unit Cost</th>
                      <th>Total Valuation</th>
                      <th>Reorder Level</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (item of sr.items; track item.productId) {
                      <tr>
                        <td><strong>{{ item.productCode }}</strong></td>
                        <td>{{ item.productName }}</td>
                        <td>{{ item.categoryName || 'General' }}</td>
                        <td>{{ item.currentStock | number:'1.2-2' }}</td>
                        <td>{{ item.baseUnit }}</td>
                        <td>₹{{ item.averageCost | number:'1.2-2' }}</td>
                        <td><strong>₹{{ item.totalValuation | number:'1.2-2' }}</strong></td>
                        <td>{{ item.reorderLevel }}</td>
                        <td>
                          <span class="badge" 
                            [class.badge-success]="item.status === 'Optimal'"
                            [class.badge-warning]="item.status === 'LowStock'"
                            [class.badge-danger]="item.status === 'OutOfStock'">
                            {{ item.status }}
                          </span>
                        </td>
                      </tr>
                    } @empty {
                      <tr>
                        <td colspan="9" class="text-center py-4 text-muted">No stock items match your criteria.</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        }

        <!-- ================= TAB 2: SALES & MARGINS ================= -->
        @if (activeTab() === 'sales' && salesReport(); as slr) {
          <div class="tab-content">
            <!-- Summary Grid -->
            <div class="summary-kpis">
              <div class="kpi-mini glass-panel highlight-blue">
                <span class="mini-label">Gross Invoiced Sales</span>
                <span class="mini-value">₹{{ slr.totalInvoiced | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Net Taxable Revenue</span>
                <span class="mini-value">₹{{ slr.netTaxableSales | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Total GST Collected</span>
                <span class="mini-value">₹{{ slr.totalTax | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel highlight-green">
                <span class="mini-label">Estimated Gross Margin</span>
                <span class="mini-value">₹{{ slr.estimatedGrossProfit | number:'1.2-2' }} ({{ slr.estimatedMarginPercent }}%)</span>
              </div>
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Invoices Count / AOV</span>
                <span class="mini-value">{{ slr.invoiceCount }} / ₹{{ slr.averageOrderValue | number:'1.2-2' }}</span>
              </div>
            </div>

            <!-- Customer Breakdown -->
            <div class="table-card glass-panel mb-4">
              <h3 class="section-title">Client-wise Revenue & Outstanding Breakdown</h3>
              <div class="table-responsive">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>Customer Name</th>
                      <th>GSTIN</th>
                      <th>Invoices</th>
                      <th>Taxable Value</th>
                      <th>Tax Amount</th>
                      <th>Gross Billed</th>
                      <th>Collected</th>
                      <th>Outstanding</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (c of slr.customers; track c.customerId) {
                      <tr>
                        <td><strong>{{ c.customerName }}</strong></td>
                        <td><code>{{ c.customerGstNumber || 'UNREGISTERED' }}</code></td>
                        <td>{{ c.invoicesCount }}</td>
                        <td>₹{{ c.subTotal | number:'1.2-2' }}</td>
                        <td>₹{{ c.taxAmount | number:'1.2-2' }}</td>
                        <td><strong>₹{{ c.totalBilled | number:'1.2-2' }}</strong></td>
                        <td class="text-success">₹{{ c.paidAmount | number:'1.2-2' }}</td>
                        <td [class.text-danger]="c.outstandingBalance > 0">
                          <strong>₹{{ c.outstandingBalance | number:'1.2-2' }}</strong>
                        </td>
                      </tr>
                    } @empty {
                      <tr><td colspan="8" class="text-center py-4 text-muted">No sales invoices recorded.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>

            <!-- Product Breakdown -->
            <div class="table-card glass-panel">
              <h3 class="section-title">Product Sales Performance</h3>
              <div class="table-responsive">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>Product Code</th>
                      <th>Product Name</th>
                      <th>Units Sold</th>
                      <th>Unit</th>
                      <th>Taxable Value</th>
                      <th>GST Amount</th>
                      <th>Total Sales Volume</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (p of slr.products; track p.productId) {
                      <tr>
                        <td><strong>{{ p.productCode }}</strong></td>
                        <td>{{ p.productName }}</td>
                        <td>{{ p.quantitySold | number:'1.2-2' }}</td>
                        <td>{{ p.unitCode }}</td>
                        <td>₹{{ p.totalTaxableAmount | number:'1.2-2' }}</td>
                        <td>₹{{ p.totalTax | number:'1.2-2' }}</td>
                        <td><strong>₹{{ p.totalSalesAmount | number:'1.2-2' }}</strong></td>
                      </tr>
                    } @empty {
                      <tr><td colspan="7" class="text-center py-4 text-muted">No product items found.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        }

        <!-- ================= TAB 3: PROCUREMENT SPEND ================= -->
        @if (activeTab() === 'purchases' && purchaseReport(); as pr) {
          <div class="tab-content">
            <!-- Summary Grid -->
            <div class="summary-kpis">
              <div class="kpi-mini glass-panel highlight-purple">
                <span class="mini-label">Total Procurement Spend</span>
                <span class="mini-value">₹{{ pr.totalBilled | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Taxable Purchase Value</span>
                <span class="mini-value">₹{{ pr.netTaxablePurchases | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel highlight-cyan">
                <span class="mini-label">Input Tax Credit (ITC)</span>
                <span class="mini-value">₹{{ pr.totalTax | number:'1.2-2' }}</span>
              </div>
              <div class="kpi-mini glass-panel">
                <span class="mini-label">Bills Count / Avg Value</span>
                <span class="mini-value">{{ pr.billCount }} / ₹{{ pr.averageBillValue | number:'1.2-2' }}</span>
              </div>
            </div>

            <!-- Supplier Breakdown -->
            <div class="table-card glass-panel">
              <h3 class="section-title">Vendor Spend & Payables Balance</h3>
              <div class="table-responsive">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>Supplier / Creditor</th>
                      <th>Supplier GSTIN</th>
                      <th>Bills Count</th>
                      <th>Taxable Purchases</th>
                      <th>Input Tax</th>
                      <th>Total Spend</th>
                      <th>Disbursed</th>
                      <th>Balance Due</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (s of pr.suppliers; track s.supplierId) {
                      <tr>
                        <td><strong>{{ s.supplierName }}</strong></td>
                        <td><code>{{ s.supplierGstNumber || 'UNREGISTERED' }}</code></td>
                        <td>{{ s.billCount }}</td>
                        <td>₹{{ s.subTotal | number:'1.2-2' }}</td>
                        <td>₹{{ s.taxAmount | number:'1.2-2' }}</td>
                        <td><strong>₹{{ s.totalBilled | number:'1.2-2' }}</strong></td>
                        <td class="text-success">₹{{ s.paidAmount | number:'1.2-2' }}</td>
                        <td [class.text-danger]="s.balanceDue > 0">
                          <strong>₹{{ s.balanceDue | number:'1.2-2' }}</strong>
                        </td>
                      </tr>
                    } @empty {
                      <tr><td colspan="8" class="text-center py-4 text-muted">No procurement bills found.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        }

        <!-- ================= TAB 4: AGING REPORT ================= -->
        @if (activeTab() === 'aging' && agingReport(); as ar) {
          <div class="tab-content">
            <!-- Filter by Type -->
            <div class="filter-card glass-panel">
              <div class="btn-group">
                <button 
                  class="btn btn-sm" 
                  [class.btn-primary]="agingType === 'All'" 
                  [class.btn-outline]="agingType !== 'All'"
                  (click)="changeAgingType('All')">
                  Both Receivables & Payables
                </button>
                <button 
                  class="btn btn-sm" 
                  [class.btn-primary]="agingType === 'Receivables'" 
                  [class.btn-outline]="agingType !== 'Receivables'"
                  (click)="changeAgingType('Receivables')">
                  Receivables Only
                </button>
                <button 
                  class="btn btn-sm" 
                  [class.btn-primary]="agingType === 'Payables'" 
                  [class.btn-outline]="agingType !== 'Payables'"
                  (click)="changeAgingType('Payables')">
                  Payables Only
                </button>
              </div>
              <span class="meta-desc">As of: {{ ar.asOfDate | date:'mediumDate' }}</span>
            </div>

            <!-- Receivables Aging Section -->
            @if (agingType === 'All' || agingType === 'Receivables') {
              <div class="aging-section mb-4">
                <h3 class="section-title">Debtors Aging (Customer Receivables)</h3>
                <div class="summary-kpis">
                  <div class="kpi-mini glass-panel highlight-blue">
                    <span class="mini-label">Total Receivables</span>
                    <span class="mini-value">₹{{ ar.receivables.totalOutstanding | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel">
                    <span class="mini-label">Current (Not Due)</span>
                    <span class="mini-value">₹{{ ar.receivables.current | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-amber">
                    <span class="mini-label">1–30 Days Overdue</span>
                    <span class="mini-value">₹{{ ar.receivables.days1To30 | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-orange">
                    <span class="mini-label">31–60 Days Overdue</span>
                    <span class="mini-value">₹{{ ar.receivables.days31To60 | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-rose">
                    <span class="mini-label">61–90 Days Overdue</span>
                    <span class="mini-value">₹{{ ar.receivables.days61To90 | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-red">
                    <span class="mini-label">90+ Days Overdue</span>
                    <span class="mini-value">₹{{ ar.receivables.days90Plus | number:'1.2-2' }}</span>
                  </div>
                </div>

                <div class="table-card glass-panel">
                  <div class="table-responsive">
                    <table class="data-table">
                      <thead>
                        <tr>
                          <th>Client Name</th>
                          <th>Total Pending</th>
                          <th>Current</th>
                          <th>1–30d</th>
                          <th>31–60d</th>
                          <th>61–90d</th>
                          <th>90d+</th>
                          <th>Open Invoices</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (p of ar.receivables.breakdown; track p.partyId) {
                          <tr>
                            <td><strong>{{ p.partyName }}</strong></td>
                            <td><strong class="text-danger">₹{{ p.totalOutstanding | number:'1.2-2' }}</strong></td>
                            <td>₹{{ p.current | number:'1.2-2' }}</td>
                            <td>₹{{ p.days1To30 | number:'1.2-2' }}</td>
                            <td>₹{{ p.days31To60 | number:'1.2-2' }}</td>
                            <td>₹{{ p.days61To90 | number:'1.2-2' }}</td>
                            <td class="text-danger">₹{{ p.days90Plus | number:'1.2-2' }}</td>
                            <td>{{ p.invoices.length }} Invoices</td>
                          </tr>
                        } @empty {
                          <tr><td colspan="8" class="text-center py-4 text-muted">No outstanding customer receivables.</td></tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              </div>
            }

            <!-- Payables Aging Section -->
            @if (agingType === 'All' || agingType === 'Payables') {
              <div class="aging-section">
                <h3 class="section-title">Creditors Aging (Supplier Payables)</h3>
                <div class="summary-kpis">
                  <div class="kpi-mini glass-panel highlight-purple">
                    <span class="mini-label">Total Payables</span>
                    <span class="mini-value">₹{{ ar.payables.totalOutstanding | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel">
                    <span class="mini-label">Current (Not Due)</span>
                    <span class="mini-value">₹{{ ar.payables.current | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-amber">
                    <span class="mini-label">1–30 Days Overdue</span>
                    <span class="mini-value">₹{{ ar.payables.days1To30 | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-orange">
                    <span class="mini-label">31–60 Days Overdue</span>
                    <span class="mini-value">₹{{ ar.payables.days31To60 | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-rose">
                    <span class="mini-label">61–90 Days Overdue</span>
                    <span class="mini-value">₹{{ ar.payables.days61To90 | number:'1.2-2' }}</span>
                  </div>
                  <div class="kpi-mini glass-panel highlight-red">
                    <span class="mini-label">90+ Days Overdue</span>
                    <span class="mini-value">₹{{ ar.payables.days90Plus | number:'1.2-2' }}</span>
                  </div>
                </div>

                <div class="table-card glass-panel">
                  <div class="table-responsive">
                    <table class="data-table">
                      <thead>
                        <tr>
                          <th>Vendor / Creditor</th>
                          <th>Total Payable</th>
                          <th>Current</th>
                          <th>1–30d</th>
                          <th>31–60d</th>
                          <th>61–90d</th>
                          <th>90d+</th>
                          <th>Open Bills</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (p of ar.payables.breakdown; track p.partyId) {
                          <tr>
                            <td><strong>{{ p.partyName }}</strong></td>
                            <td><strong class="text-warning">₹{{ p.totalOutstanding | number:'1.2-2' }}</strong></td>
                            <td>₹{{ p.current | number:'1.2-2' }}</td>
                            <td>₹{{ p.days1To30 | number:'1.2-2' }}</td>
                            <td>₹{{ p.days31To60 | number:'1.2-2' }}</td>
                            <td>₹{{ p.days61To90 | number:'1.2-2' }}</td>
                            <td class="text-danger">₹{{ p.days90Plus | number:'1.2-2' }}</td>
                            <td>{{ p.invoices.length }} Bills</td>
                          </tr>
                        } @empty {
                          <tr><td colspan="8" class="text-center py-4 text-muted">No outstanding vendor payables.</td></tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              </div>
            }
          </div>
        }

        <!-- ================= TAB 5: STATUTORY GST ================= -->
        @if (activeTab() === 'tax' && taxReport(); as tr) {
          <div class="tab-content">
            <!-- Statutory Tax Net Reconciliation Cards -->
            <div class="tax-recon-grid">
              <!-- Outward Box -->
              <div class="tax-box glass-panel">
                <h4 class="box-title">Outward Supply (Sales Output Tax)</h4>
                <div class="box-row">
                  <span>Taxable Sales:</span>
                  <strong>₹{{ tr.totalTaxableOutward | number:'1.2-2' }}</strong>
                </div>
                <div class="box-row">
                  <span>Output CGST:</span>
                  <span>₹{{ tr.totalOutputCgst | number:'1.2-2' }}</span>
                </div>
                <div class="box-row">
                  <span>Output SGST:</span>
                  <span>₹{{ tr.totalOutputSgst | number:'1.2-2' }}</span>
                </div>
                <div class="box-row">
                  <span>Output IGST:</span>
                  <span>₹{{ tr.totalOutputIgst | number:'1.2-2' }}</span>
                </div>
                <div class="box-total">
                  <span>Total Output Tax:</span>
                  <strong class="text-primary">₹{{ tr.totalOutputTax | number:'1.2-2' }}</strong>
                </div>
              </div>

              <!-- Inward Box -->
              <div class="tax-box glass-panel">
                <h4 class="box-title">Inward Supply (ITC Credit)</h4>
                <div class="box-row">
                  <span>Taxable Purchases:</span>
                  <strong>₹{{ tr.totalTaxableInward | number:'1.2-2' }}</strong>
                </div>
                <div class="box-row">
                  <span>Input CGST:</span>
                  <span>₹{{ tr.totalInputCgst | number:'1.2-2' }}</span>
                </div>
                <div class="box-row">
                  <span>Input SGST:</span>
                  <span>₹{{ tr.totalInputSgst | number:'1.2-2' }}</span>
                </div>
                <div class="box-row">
                  <span>Input IGST:</span>
                  <span>₹{{ tr.totalInputIgst | number:'1.2-2' }}</span>
                </div>
                <div class="box-total">
                  <span>Total Input Tax Credit:</span>
                  <strong class="text-success">₹{{ tr.totalInputTax | number:'1.2-2' }}</strong>
                </div>
              </div>

              <!-- Net Payable Box -->
              <div class="tax-box glass-panel highlight-amber">
                <h4 class="box-title">Net Statutory Tax Payable</h4>
                <div class="box-row">
                  <span>Net CGST:</span>
                  <span>₹{{ tr.netCgstPayable | number:'1.2-2' }}</span>
                </div>
                <div class="box-row">
                  <span>Net SGST:</span>
                  <span>₹{{ tr.netSgstPayable | number:'1.2-2' }}</span>
                </div>
                <div class="box-row">
                  <span>Net IGST:</span>
                  <span>₹{{ tr.netIgstPayable | number:'1.2-2' }}</span>
                </div>
                <div class="box-total">
                  <span>Net Remittance Due:</span>
                  <strong class="text-warning text-xl">₹{{ tr.netTotalTaxPayable | number:'1.2-2' }}</strong>
                </div>
              </div>
            </div>

            <!-- Outward HSN Breakdown Table -->
            <div class="table-card glass-panel mb-4">
              <h3 class="section-title">Outward Supplies: HSN / SAC Summary</h3>
              <div class="table-responsive">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>HSN / SAC</th>
                      <th>Description</th>
                      <th>Quantity</th>
                      <th>Unit</th>
                      <th>Taxable Value</th>
                      <th>CGST</th>
                      <th>SGST</th>
                      <th>IGST</th>
                      <th>Total Tax</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (h of tr.outwardHsnBreakdown; track h.hsnCode) {
                      <tr>
                        <td><code>{{ h.hsnCode }}</code></td>
                        <td>{{ h.description }}</td>
                        <td>{{ h.quantity | number:'1.2-2' }}</td>
                        <td>{{ h.unitCode }}</td>
                        <td>₹{{ h.totalTaxableValue | number:'1.2-2' }}</td>
                        <td>₹{{ h.cgstAmount | number:'1.2-2' }}</td>
                        <td>₹{{ h.sgstAmount | number:'1.2-2' }}</td>
                        <td>₹{{ h.igstAmount | number:'1.2-2' }}</td>
                        <td><strong>₹{{ h.totalTaxAmount | number:'1.2-2' }}</strong></td>
                      </tr>
                    } @empty {
                      <tr><td colspan="9" class="text-center py-4 text-muted">No outward HSN transactions.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>

            <!-- Inward HSN Breakdown Table -->
            <div class="table-card glass-panel">
              <h3 class="section-title">Inward Supplies: Input Tax Credit HSN Classification</h3>
              <div class="table-responsive">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>HSN / SAC</th>
                      <th>Description</th>
                      <th>Quantity</th>
                      <th>Unit</th>
                      <th>Taxable Value</th>
                      <th>CGST Credit</th>
                      <th>SGST Credit</th>
                      <th>IGST Credit</th>
                      <th>Total ITC</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (h of tr.inwardHsnBreakdown; track h.hsnCode) {
                      <tr>
                        <td><code>{{ h.hsnCode }}</code></td>
                        <td>{{ h.description }}</td>
                        <td>{{ h.quantity | number:'1.2-2' }}</td>
                        <td>{{ h.unitCode }}</td>
                        <td>₹{{ h.totalTaxableValue | number:'1.2-2' }}</td>
                        <td>₹{{ h.cgstAmount | number:'1.2-2' }}</td>
                        <td>₹{{ h.sgstAmount | number:'1.2-2' }}</td>
                        <td>₹{{ h.igstAmount | number:'1.2-2' }}</td>
                        <td><strong>₹{{ h.totalTaxAmount | number:'1.2-2' }}</strong></td>
                      </tr>
                    } @empty {
                      <tr><td colspan="9" class="text-center py-4 text-muted">No inward HSN transactions.</td></tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        }
      }
    </div>
  `,
  styles: [`
    .reports-page {
      padding: 32px;
      display: flex;
      flex-direction: column;
      gap: 24px;
    }

    .portal-header {
      padding: 28px 32px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 20px;
    }

    .portal-title {
      font-size: 1.875rem;
      font-weight: 800;
      color: var(--text-main);
      margin: 8px 0 6px 0;
    }

    .portal-subtitle {
      font-size: 0.9375rem;
      color: var(--text-muted);
      margin: 0;
    }

    .header-actions {
      display: flex;
      gap: 12px;
    }

    .tabs-bar {
      display: flex;
      gap: 8px;
      padding: 8px;
      overflow-x: auto;
    }

    .tab-btn {
      padding: 10px 18px;
      background: transparent;
      border: none;
      border-radius: var(--radius-sm);
      color: var(--text-muted);
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.2s ease;
      white-space: nowrap;
    }

    .tab-btn:hover {
      color: var(--text-main);
      background: rgba(255, 255, 255, 0.05);
    }

    .tab-btn.active {
      background: var(--primary);
      color: #fff;
    }

    .tab-content {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .filter-card {
      padding: 14px 20px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 12px;
    }

    .checkbox-label {
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
    }

    .summary-kpis {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 16px;
    }

    .kpi-mini {
      padding: 16px 20px;
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .mini-label {
      font-size: 0.6875rem;
      text-transform: uppercase;
      font-weight: 700;
      letter-spacing: 0.05em;
      color: var(--text-muted);
    }

    .mini-value {
      font-size: 1.25rem;
      font-weight: 700;
      color: var(--text-main);
    }

    .table-card {
      padding: 24px;
    }

    .section-title {
      font-size: 1.125rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0 0 16px 0;
    }

    .tax-recon-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
      gap: 20px;
    }

    .tax-box {
      padding: 24px;
      display: flex;
      flex-direction: column;
      gap: 12px;
    }

    .box-title {
      font-size: 1rem;
      font-weight: 700;
      color: var(--text-main);
      margin: 0 0 4px 0;
      border-bottom: 1px solid var(--border-color);
      padding-bottom: 8px;
    }

    .box-row {
      display: flex;
      justify-content: space-between;
      font-size: 0.875rem;
      color: var(--text-muted);
    }

    .box-total {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 0.9375rem;
      font-weight: 700;
      border-top: 1px solid var(--border-color);
      padding-top: 10px;
      margin-top: 4px;
    }

    .text-xl {
      font-size: 1.35rem;
    }

    .highlight-blue { border-left: 4px solid #3b82f6; }
    .highlight-purple { border-left: 4px solid #8b5cf6; }
    .highlight-green { border-left: 4px solid #10b981; }
    .highlight-cyan { border-left: 4px solid #06b6d4; }
    .highlight-amber { border-left: 4px solid #f59e0b; }
    .highlight-orange { border-left: 4px solid #f97316; }
    .highlight-rose { border-left: 4px solid #f43f5e; }
    .highlight-red { border-left: 4px solid #ef4444; }

    .loading-state {
      padding: 48px;
      text-align: center;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 16px;
      color: var(--text-muted);
    }

    .spinner {
      width: 36px;
      height: 36px;
      border: 3px solid rgba(255, 255, 255, 0.1);
      border-top-color: var(--primary);
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }

    @keyframes spin {
      to { transform: rotate(360deg); }
    }

    .error-banner {
      padding: 16px 20px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      background: rgba(239, 68, 68, 0.1);
      border: 1px solid rgba(239, 68, 68, 0.3);
      color: #ef4444;
    }

    .btn-group {
      display: flex;
      gap: 6px;
    }

    .mb-4 { margin-bottom: 24px; }
  `]
})
export class ReportsPortalComponent implements OnInit {
  private readonly reportsService = inject(ReportsService);

  readonly activeTab = signal<ReportTab>('stock');
  readonly loading = signal<boolean>(false);
  readonly error = signal<string | null>(null);

  // Tab Data Signals
  readonly stockReport = signal<StockValuationReport | null>(null);
  readonly salesReport = signal<SalesReport | null>(null);
  readonly purchaseReport = signal<PurchaseReport | null>(null);
  readonly agingReport = signal<ConsolidatedAgingReport | null>(null);
  readonly taxReport = signal<StatutoryTaxReport | null>(null);

  // Filters
  stockLowOnly: boolean = false;
  agingType: string = 'All';

  ngOnInit(): void {
    this.loadStockReport();
  }

  switchTab(tab: ReportTab): void {
    this.activeTab.set(tab);
    this.refreshCurrentTab();
  }

  refreshCurrentTab(): void {
    switch (this.activeTab()) {
      case 'stock':
        this.loadStockReport();
        break;
      case 'sales':
        this.loadSalesReport();
        break;
      case 'purchases':
        this.loadPurchaseReport();
        break;
      case 'aging':
        this.loadAgingReport();
        break;
      case 'tax':
        this.loadTaxReport();
        break;
    }
  }

  loadStockReport(): void {
    this.loading.set(true);
    this.error.set(null);
    this.reportsService.getStockValuationReport(undefined, undefined, this.stockLowOnly).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.stockReport.set(res.data);
        } else {
          this.error.set(res.errors?.[0]?.message || 'Failed to load stock valuation report.');
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.error?.message || 'Failed to connect to stock report service.');
        this.loading.set(false);
      }
    });
  }

  loadSalesReport(): void {
    this.loading.set(true);
    this.error.set(null);
    this.reportsService.getSalesReport().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.salesReport.set(res.data);
        } else {
          this.error.set(res.errors?.[0]?.message || 'Failed to load sales report.');
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.error?.message || 'Failed to connect to sales report service.');
        this.loading.set(false);
      }
    });
  }

  loadPurchaseReport(): void {
    this.loading.set(true);
    this.error.set(null);
    this.reportsService.getPurchaseReport().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.purchaseReport.set(res.data);
        } else {
          this.error.set(res.errors?.[0]?.message || 'Failed to load procurement report.');
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.error?.message || 'Failed to connect to purchase report service.');
        this.loading.set(false);
      }
    });
  }

  changeAgingType(type: string): void {
    this.agingType = type;
    this.loadAgingReport();
  }

  loadAgingReport(): void {
    this.loading.set(true);
    this.error.set(null);
    this.reportsService.getAgingReport(this.agingType).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.agingReport.set(res.data);
        } else {
          this.error.set(res.errors?.[0]?.message || 'Failed to load aging report.');
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.error?.message || 'Failed to connect to aging report service.');
        this.loading.set(false);
      }
    });
  }

  loadTaxReport(): void {
    this.loading.set(true);
    this.error.set(null);
    this.reportsService.getTaxSummaryReport().subscribe({
      next: res => {
        if (res.success && res.data) {
          this.taxReport.set(res.data);
        } else {
          this.error.set(res.errors?.[0]?.message || 'Failed to load statutory tax report.');
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(err.error?.message || 'Failed to connect to tax report service.');
        this.loading.set(false);
      }
    });
  }

  exportToCsv(): void {
    // Basic CSV download client-side trigger
    const tab = this.activeTab();
    const csvContent = "data:text/csv;charset=utf-8,Report,ExportDate\n" + tab + "," + new Date().toISOString();
    const encodedUri = encodeURI(csvContent);
    const link = document.createElement("a");
    link.setAttribute("href", encodedUri);
    link.setAttribute("download", `report_${tab}_${new Date().toISOString().substring(0, 10)}.csv`);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  printReport(): void {
    window.print();
  }
}
