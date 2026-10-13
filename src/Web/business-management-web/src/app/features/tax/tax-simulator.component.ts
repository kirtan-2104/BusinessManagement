import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TaxService } from '../../core/services/tax.service';
import {
  TaxCalculationDetail,
  SimulateTaxRequest,
  TaxRegime
} from '../../core/models/tax.models';

interface StateOption {
  code: string;
  name: string;
}

@Component({
  selector: 'app-tax-simulator',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Tax Engine Simulator & Rule Tester</h1>
          <p class="page-subtitle">Interactive statutory engine preview for intra-state vs inter-state supply, RCM, and multi-regime validation</p>
        </div>
      </div>

      <div class="simulator-layout">
        <!-- Input Form Card -->
        <div class="glass-panel form-panel">
          <h2 class="panel-title">⚙️ Transaction Parameters</h2>

          <div class="form-group">
            <label class="form-label">Tax Regime</label>
            <select class="form-select" [(ngModel)]="request.regime" (change)="runSimulation()" id="sim-regime">
              <option [ngValue]="TaxRegime.GST_India">India GST (Dual-Component / Place of Supply)</option>
              <option [ngValue]="TaxRegime.VAT_Standard">International VAT (Standard Flat Rate)</option>
            </select>
          </div>

          <div class="form-row">
            <div class="form-group flex-1">
              <label class="form-label">Origin State (Supplier Branch) *</label>
              <select class="form-select" [(ngModel)]="request.originStateCode" (change)="runSimulation()" id="sim-origin-state">
                @for (state of indianStates; track state.code) {
                  <option [value]="state.code">{{ state.code }} - {{ state.name }}</option>
                }
              </select>
            </div>
            <div class="form-group flex-1">
              <label class="form-label">Destination / Place of Supply *</label>
              <select class="form-select" [(ngModel)]="request.destinationStateCode" (change)="runSimulation()" id="sim-dest-state">
                @for (state of indianStates; track state.code) {
                  <option [value]="state.code">{{ state.code }} - {{ state.name }}</option>
                }
              </select>
            </div>
          </div>

          <div class="form-group">
            <label class="form-label">Taxable Amount (₹) *</label>
            <input
              type="number"
              step="100"
              class="form-control amount-input"
              [(ngModel)]="request.taxableAmount"
              (ngModelChange)="runSimulation()"
              id="sim-taxable-amount" />
          </div>

          <div class="form-group">
            <label class="form-label">Statutory Rate (%)</label>
            <div class="rate-presets mb-2">
              @for (preset of [0, 5, 12, 18, 28]; track preset) {
                <button
                  type="button"
                  class="preset-btn"
                  [class.active]="request.taxRatePercent === preset"
                  (click)="setRate(preset)">
                  {{ preset }}%
                </button>
              }
            </div>
            <input
              type="number"
              step="0.01"
              class="form-control"
              [(ngModel)]="request.taxRatePercent"
              (ngModelChange)="runSimulation()"
              placeholder="Custom rate percentage..."
              id="sim-tax-rate" />
          </div>

          <div class="form-row">
            <div class="form-group flex-1">
              <label class="form-label">HSN/SAC Classification Code</label>
              <input
                type="text"
                class="form-control"
                [(ngModel)]="request.hsnCode"
                (ngModelChange)="runSimulation()"
                placeholder="e.g. 3901"
                id="sim-hsn-code" />
            </div>
            <div class="form-group flex-1 d-flex-center mt-3">
              <label class="checkbox-label">
                <input
                  type="checkbox"
                  [(ngModel)]="request.isReverseCharge"
                  (ngModelChange)="runSimulation()"
                  id="sim-rcm-toggle" />
                <span>Reverse Charge (RCM)</span>
              </label>
            </div>
          </div>
        </div>

        <!-- Live Output Breakdown Card -->
        <div class="glass-panel result-panel">
          <div class="result-header">
            <h2 class="panel-title mb-0">📊 Calculation Breakdown</h2>
            @if (result()) {
              <span class="supply-badge" [class.badge-intra]="!result()!.isInterstate" [class.badge-inter]="result()!.isInterstate" id="badge-supply-type">
                {{ result()!.isInterstate ? '🌐 Inter-State Supply (IGST)' : '🏠 Intra-State Supply (CGST + SGST)' }}
              </span>
            }
          </div>

          @if (calculating()) {
            <div class="loading-box">
              <div class="spinner"></div>
              <span>Computing statutory tax breakdown...</span>
            </div>
          } @else if (result()) {
            <div class="breakdown-grid mt-3">
              <!-- Summary Numbers -->
              <div class="summary-row">
                <span class="label">Taxable Subtotal</span>
                <span class="value">₹{{ result()!.taxableAmount | number:'1.2-2' }}</span>
              </div>

              @if (result()!.regime === TaxRegime.GST_India) {
                @if (!result()!.isInterstate) {
                  <div class="tax-component-card cgst-card">
                    <div class="comp-title">Central GST (CGST)</div>
                    <div class="comp-rate">Rate: {{ result()!.cgstRate }}%</div>
                    <div class="comp-amount">₹{{ result()!.cgstAmount | number:'1.2-2' }}</div>
                  </div>

                  <div class="tax-component-card sgst-card">
                    <div class="comp-title">State GST (SGST)</div>
                    <div class="comp-rate">Rate: {{ result()!.sgstRate }}%</div>
                    <div class="comp-amount">₹{{ result()!.sgstAmount | number:'1.2-2' }}</div>
                  </div>
                } @else {
                  <div class="tax-component-card igst-card">
                    <div class="comp-title">Integrated GST (IGST)</div>
                    <div class="comp-rate">Rate: {{ result()!.igstRate }}%</div>
                    <div class="comp-amount">₹{{ result()!.igstAmount | number:'1.2-2' }}</div>
                  </div>
                }
              } @else if (result()!.regime === TaxRegime.VAT_Standard) {
                <div class="tax-component-card vat-card">
                  <div class="comp-title">Value Added Tax (VAT)</div>
                  <div class="comp-rate">Rate: {{ result()!.vatRate }}%</div>
                  <div class="comp-amount">₹{{ result()!.vatAmount | number:'1.2-2' }}</div>
                </div>
              }

              @if (result()!.isReverseCharge) {
                <div class="rcm-notice-box">
                  <span class="rcm-icon">⚡</span>
                  <div>
                    <strong>Reverse Charge Mechanism (RCM) Applicable:</strong>
                    Tax amount is payable directly to government by recipient, not added to vendor payable balance.
                  </div>
                </div>
              }

              <div class="summary-divider"></div>

              <div class="summary-row font-medium">
                <span class="label">Total Tax Amount ({{ result()!.totalRatePercent }}%)</span>
                <span class="value text-primary">₹{{ result()!.totalTaxAmount | number:'1.2-2' }}</span>
              </div>

              <div class="summary-row grand-total-row">
                <span class="label">Gross Invoice Amount</span>
                <span class="value text-success">₹{{ result()!.totalLineAmount | number:'1.2-2' }}</span>
              </div>
            </div>
          }
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      padding: 1.5rem;
      max-width: 1400px;
      margin: 0 auto;
    }
    .page-header { margin-bottom: 1.5rem; }
    .page-title { font-size: 1.75rem; font-weight: 700; color: #0f172a; margin: 0; }
    .page-subtitle { font-size: 0.9rem; color: #64748b; margin-top: 0.25rem; }
    .simulator-layout {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1.5rem;
    }
    @media (max-width: 992px) {
      .simulator-layout { grid-template-columns: 1fr; }
    }
    .glass-panel {
      background: rgba(255, 255, 255, 0.85);
      backdrop-filter: blur(12px);
      border: 1px solid rgba(226, 232, 240, 0.8);
      border-radius: 14px;
      padding: 1.5rem;
      box-shadow: 0 4px 16px rgba(0, 0, 0, 0.04);
    }
    .panel-title {
      font-size: 1.15rem;
      font-weight: 700;
      color: #1e293b;
      margin-top: 0;
      margin-bottom: 1.25rem;
      border-bottom: 1px solid #f1f5f9;
      padding-bottom: 0.75rem;
    }
    .form-group { margin-bottom: 1.25rem; }
    .form-row { display: flex; gap: 1rem; }
    .flex-1 { flex: 1; }
    .form-label { display: block; font-size: 0.85rem; font-weight: 600; color: #334155; margin-bottom: 0.35rem; }
    .form-control, .form-select {
      width: 100%;
      padding: 0.6rem 0.8rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.9rem;
      background: #ffffff;
      box-sizing: border-box;
    }
    .amount-input {
      font-size: 1.1rem;
      font-weight: 700;
      color: #0f172a;
    }
    .rate-presets {
      display: flex;
      gap: 0.5rem;
      margin-bottom: 0.5rem;
    }
    .preset-btn {
      flex: 1;
      padding: 0.4rem 0.5rem;
      border: 1px solid #cbd5e1;
      background: #f8fafc;
      border-radius: 6px;
      font-weight: 700;
      font-size: 0.8rem;
      cursor: pointer;
      transition: all 0.15s ease;
    }
    .preset-btn:hover { background: #e2e8f0; }
    .preset-btn.active {
      background: #3b82f6;
      border-color: #2563eb;
      color: #ffffff;
    }
    .checkbox-label {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.85rem;
      font-weight: 600;
      color: #334155;
      cursor: pointer;
    }
    .d-flex-center {
      display: flex;
      align-items: center;
    }
    .result-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid #f1f5f9;
      padding-bottom: 0.75rem;
    }
    .supply-badge {
      display: inline-block;
      padding: 0.35rem 0.75rem;
      border-radius: 20px;
      font-size: 0.8rem;
      font-weight: 700;
    }
    .badge-intra { background: #dcfce7; color: #166534; }
    .badge-inter { background: #e0f2fe; color: #0369a1; }
    .breakdown-grid {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }
    .summary-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 0.95rem;
      color: #334155;
    }
    .grand-total-row {
      font-size: 1.25rem;
      font-weight: 800;
      background: #f8fafc;
      padding: 1rem;
      border-radius: 10px;
      border: 1px solid #e2e8f0;
    }
    .tax-component-card {
      padding: 1rem;
      border-radius: 10px;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }
    .cgst-card { background: rgba(59, 130, 246, 0.08); border: 1px solid rgba(59, 130, 246, 0.3); }
    .sgst-card { background: rgba(16, 185, 129, 0.08); border: 1px solid rgba(16, 185, 129, 0.3); }
    .igst-card { background: rgba(139, 92, 246, 0.08); border: 1px solid rgba(139, 92, 246, 0.3); }
    .vat-card { background: rgba(245, 158, 11, 0.08); border: 1px solid rgba(245, 158, 11, 0.3); }
    .comp-title { font-weight: 700; font-size: 0.9rem; color: #1e293b; }
    .comp-rate { font-size: 0.8rem; color: #64748b; }
    .comp-amount { font-size: 1.15rem; font-weight: 800; color: #0f172a; }
    .rcm-notice-box {
      display: flex;
      gap: 0.75rem;
      align-items: center;
      background: #fffbeb;
      border: 1px solid #fde68a;
      border-radius: 8px;
      padding: 0.85rem;
      font-size: 0.8rem;
      color: #92400e;
    }
    .rcm-icon { font-size: 1.25rem; }
    .summary-divider {
      height: 1px;
      background: #e2e8f0;
      margin: 0.25rem 0;
    }
    .font-medium { font-weight: 600; }
    .text-primary { color: #2563eb; }
    .text-success { color: #16a34a; }
    .mb-0 { margin-bottom: 0; }
    .mt-3 { margin-top: 1rem; }
    .loading-box {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 2rem;
      justify-content: center;
      color: #64748b;
    }
    .spinner {
      width: 24px;
      height: 24px;
      border: 2px solid #e2e8f0;
      border-top-color: #3b82f6;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class TaxSimulatorComponent implements OnInit {
  private readonly taxService = inject(TaxService);

  readonly TaxRegime = TaxRegime;
  readonly calculating = signal<boolean>(false);
  readonly result = signal<TaxCalculationDetail | null>(null);

  readonly indianStates: StateOption[] = [
    { code: '27', name: 'Maharashtra' },
    { code: '24', name: 'Gujarat' },
    { code: '07', name: 'Delhi' },
    { code: '29', name: 'Karnataka' },
    { code: '33', name: 'Tamil Nadu' },
    { code: '06', name: 'Haryana' },
    { code: '19', name: 'West Bengal' },
    { code: '09', name: 'Uttar Pradesh' },
    { code: '08', name: 'Rajasthan' },
    { code: '03', name: 'Punjab' }
  ];

  request: SimulateTaxRequest = {
    taxableAmount: 100000,
    taxRatePercent: 18.00,
    originStateCode: '27',       // Maharashtra
    destinationStateCode: '27',  // Maharashtra
    hsnCode: '3901',
    regime: TaxRegime.GST_India,
    isReverseCharge: false
  };

  ngOnInit(): void {
    this.runSimulation();
  }

  setRate(rate: number): void {
    this.request.taxRatePercent = rate;
    this.runSimulation();
  }

  runSimulation(): void {
    this.calculating.set(true);

    this.taxService.simulateTax(this.request).subscribe({
      next: (res) => {
        this.result.set(res.data);
        this.calculating.set(false);
      },
      error: () => {
        this.calculating.set(false);
      }
    });
  }
}
