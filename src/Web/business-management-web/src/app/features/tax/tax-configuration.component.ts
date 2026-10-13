import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TaxService } from '../../core/services/tax.service';
import {
  TenantTaxConfiguration,
  UpdateTaxConfigurationRequest,
  TaxRegime
} from '../../core/models/tax.models';

interface StateOption {
  code: string;
  name: string;
}

@Component({
  selector: 'app-tax-configuration',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <div class="page-header">
        <div>
          <h1 class="page-title">Tax Configuration & Compliance</h1>
          <p class="page-subtitle">Multi-country tax regime settings, statutory registration credentials, and CA compliance policies</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-primary" (click)="saveConfiguration()" [disabled]="saving() || !formValid()" id="btn-save-tax-config">
            {{ saving() ? 'Saving...' : '💾 Save Settings' }}
          </button>
        </div>
      </div>

      <!-- Statutory CA Verification Warning Alert (BR-DOC-01, DEC-TAX-01) -->
      <div class="statutory-banner" id="ca-statutory-notice">
        <div class="statutory-icon">⚠️</div>
        <div class="statutory-body">
          <div class="statutory-title">Statutory Verification Notice (DEC-TAX-01 / BR-DOC-01)</div>
          <div class="statutory-desc">
            Tax engine configurations, GSTIN registrations, and applicable HSN/SAC rate mappings must be verified by a qualified
            Chartered Accountant (CA) or jurisdiction-licensed tax professional prior to generating official production tax invoices.
          </div>
        </div>
      </div>

      @if (saveSuccessMessage()) {
        <div class="alert alert-success mt-3" id="alert-tax-config-success">
          ✅ {{ saveSuccessMessage() }}
        </div>
      }

      @if (errorMessage()) {
        <div class="alert alert-danger mt-3" id="alert-tax-config-error">
          ⚠️ {{ errorMessage() }}
        </div>
      }

      @if (loading()) {
        <div class="loading-state glass-panel mt-4">
          <div class="spinner"></div>
          <p>Loading tenant tax profile...</p>
        </div>
      } @else {
        <div class="config-grid mt-4">
          <!-- Main Registration Panel -->
          <div class="glass-panel config-panel">
            <h2 class="panel-title">🏛️ Jurisdiction & Tax Regime</h2>
            <div class="form-group">
              <label class="form-label">Tax Regime</label>
              <select class="form-select" [(ngModel)]="formData.taxRegime" (change)="onRegimeChange()" id="select-tax-regime">
                <option [ngValue]="TaxRegime.GST_India">India GST (CGST / SGST / IGST + HSN)</option>
                <option [ngValue]="TaxRegime.VAT_Standard">International VAT (Standard Value Added Tax)</option>
                <option [ngValue]="TaxRegime.SalesTax_US">US Sales Tax Framework</option>
                <option [ngValue]="TaxRegime.None">None (Tax Exempt / Non-Taxable)</option>
              </select>
              <span class="field-hint">Defines statutory split calculation (e.g. 50/50 intra-state CGST+SGST vs 100% inter-state IGST).</span>
            </div>

            <div class="form-row">
              <div class="form-group flex-1">
                <label class="form-label">Tax Registration Number (GSTIN / VAT ID) *</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formData.taxRegistrationNumber"
                  (ngModelChange)="onGstinInput($event)"
                  placeholder="e.g. 27AAPFU0939F1ZV"
                  id="input-tax-reg-number" />
                <div class="validation-status mt-1">
                  @if (isGstinValid()) {
                    <span class="badge badge-success">✓ Valid GSTIN Format</span>
                  } @else if (formData.taxRegime === TaxRegime.GST_India && formData.taxRegistrationNumber) {
                    <span class="badge badge-warning">15 characters required (e.g. 27AAPFU0939F1ZV)</span>
                  }
                </div>
              </div>

              <div class="form-group flex-1">
                <label class="form-label">Registered Country Code *</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formData.registeredCountryCode"
                  placeholder="IN"
                  maxlength="2"
                  id="input-country-code" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group flex-1">
                <label class="form-label">Registered State / Province Code *</label>
                <select class="form-select" [(ngModel)]="formData.registeredStateCode" id="select-state-code">
                  <option value="">-- Select State --</option>
                  @for (state of indianStates; track state.code) {
                    <option [value]="state.code">{{ state.code }} - {{ state.name }}</option>
                  }
                </select>
                <span class="field-hint">Determines intra-state vs inter-state tax origin.</span>
              </div>

              <div class="form-group flex-1">
                <label class="form-label">Permanent Account Number (PAN)</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formData.panNumber"
                  placeholder="e.g. AAPFU0939F"
                  maxlength="10"
                  id="input-pan-number" />
              </div>
            </div>

            <div class="form-row">
              <div class="form-group flex-1">
                <label class="form-label">Legal Name on Certificate *</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formData.legalName"
                  placeholder="e.g. Enterprise Polymers & Trading Pvt Ltd"
                  id="input-legal-name" />
              </div>

              <div class="form-group flex-1">
                <label class="form-label">Trade / Operating Name</label>
                <input
                  type="text"
                  class="form-control"
                  [(ngModel)]="formData.tradeName"
                  placeholder="e.g. EPT Plastics"
                  id="input-trade-name" />
              </div>
            </div>
          </div>

          <!-- Policy & Safeguards Panel -->
          <div class="glass-panel config-panel">
            <h2 class="panel-title">⚖️ Compliance Rules & Behavior</h2>

            <div class="toggle-card">
              <div class="toggle-info">
                <div class="toggle-title">Composition Scheme (India GST)</div>
                <div class="toggle-desc">When enabled, tenant cannot collect tax from customers or claim Input Tax Credit (ITC).</div>
              </div>
              <label class="switch">
                <input type="checkbox" [(ngModel)]="formData.isCompositionScheme" id="toggle-composition" />
                <span class="slider"></span>
              </label>
            </div>

            <div class="toggle-card">
              <div class="toggle-info">
                <div class="toggle-title">Tax-Inclusive Pricing Mode</div>
                <div class="toggle-desc">When enabled, catalog item prices already contain applicable tax; otherwise tax is added on top.</div>
              </div>
              <label class="switch">
                <input type="checkbox" [(ngModel)]="formData.isTaxInclusivePricing" id="toggle-inclusive-pricing" />
                <span class="slider"></span>
              </label>
            </div>

            <div class="toggle-card">
              <div class="toggle-info">
                <div class="toggle-title">Reverse Charge Mechanism (RCM)</div>
                <div class="toggle-desc">Support RCM for Goods Transport Agencies (SAC 9965) and legal services where recipient pays tax.</div>
              </div>
              <label class="switch">
                <input type="checkbox" [(ngModel)]="formData.enableRcm" id="toggle-rcm" />
                <span class="slider"></span>
              </label>
            </div>

            <!-- CA Acknowledgement Checkbox -->
            <div class="ca-acknowledgement-box">
              <label class="checkbox-label">
                <input
                  type="checkbox"
                  [(ngModel)]="formData.acknowledgeCaVerification"
                  id="checkbox-ca-ack" />
                <span>
                  <strong>Statutory CA Sign-Off Acknowledgement:</strong>
                  I confirm that our business's GSTIN registration details, operating state code, and applicable tax schemes have been
                  reviewed and verified by our qualified Chartered Accountant / statutory tax advisor.
                </span>
              </label>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .page-container {
      padding: 1.5rem;
      max-width: 1400px;
      margin: 0 auto;
    }
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
    }
    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: #0f172a;
      margin: 0;
    }
    .page-subtitle {
      font-size: 0.9rem;
      color: #64748b;
      margin-top: 0.25rem;
    }
    .statutory-banner {
      display: flex;
      gap: 1rem;
      align-items: flex-start;
      background: linear-gradient(135deg, rgba(245, 158, 11, 0.12), rgba(217, 119, 6, 0.08));
      border: 1px solid rgba(245, 158, 11, 0.4);
      border-radius: 12px;
      padding: 1.25rem;
    }
    .statutory-icon {
      font-size: 1.75rem;
      line-height: 1;
    }
    .statutory-title {
      font-weight: 700;
      color: #b45309;
      font-size: 1rem;
      margin-bottom: 0.25rem;
    }
    .statutory-desc {
      font-size: 0.875rem;
      color: #78350f;
      line-height: 1.5;
    }
    .config-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1.5rem;
    }
    @media (max-width: 992px) {
      .config-grid {
        grid-template-columns: 1fr;
      }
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
    .form-group {
      margin-bottom: 1.25rem;
    }
    .form-row {
      display: flex;
      gap: 1rem;
    }
    .flex-1 { flex: 1; }
    .form-label {
      display: block;
      font-size: 0.85rem;
      font-weight: 600;
      color: #334155;
      margin-bottom: 0.35rem;
    }
    .form-control, .form-select {
      width: 100%;
      padding: 0.6rem 0.8rem;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 0.9rem;
      background: #ffffff;
      color: #0f172a;
      transition: border-color 0.15s ease;
    }
    .form-control:focus, .form-select:focus {
      outline: none;
      border-color: #3b82f6;
      box-shadow: 0 0 0 3px rgba(59, 130, 246, 0.15);
    }
    .field-hint {
      display: block;
      font-size: 0.75rem;
      color: #64748b;
      margin-top: 0.25rem;
    }
    .toggle-card {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 1rem;
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 10px;
      margin-bottom: 1rem;
    }
    .toggle-title {
      font-weight: 600;
      font-size: 0.9rem;
      color: #1e293b;
    }
    .toggle-desc {
      font-size: 0.8rem;
      color: #64748b;
      margin-top: 0.2rem;
    }
    .switch {
      position: relative;
      display: inline-block;
      width: 48px;
      height: 26px;
      flex-shrink: 0;
    }
    .switch input { opacity: 0; width: 0; height: 0; }
    .slider {
      position: absolute;
      cursor: pointer;
      top: 0; left: 0; right: 0; bottom: 0;
      background-color: #cbd5e1;
      transition: .3s;
      border-radius: 26px;
    }
    .slider:before {
      position: absolute;
      content: "";
      height: 20px;
      width: 20px;
      left: 3px;
      bottom: 3px;
      background-color: white;
      transition: .3s;
      border-radius: 50%;
    }
    input:checked + .slider { background-color: #3b82f6; }
    input:checked + .slider:before { transform: translateX(22px); }
    .ca-acknowledgement-box {
      margin-top: 1.5rem;
      padding: 1rem;
      background: rgba(59, 130, 246, 0.05);
      border: 1px solid rgba(59, 130, 246, 0.3);
      border-radius: 10px;
    }
    .checkbox-label {
      display: flex;
      align-items: flex-start;
      gap: 0.75rem;
      cursor: pointer;
      font-size: 0.85rem;
      color: #1e293b;
      line-height: 1.5;
    }
    .checkbox-label input {
      margin-top: 0.2rem;
      width: 18px;
      height: 18px;
    }
    .btn {
      padding: 0.6rem 1.25rem;
      border-radius: 8px;
      font-weight: 600;
      font-size: 0.875rem;
      cursor: pointer;
      border: none;
      transition: all 0.15s ease;
    }
    .btn-primary {
      background: linear-gradient(135deg, #2563eb, #1d4ed8);
      color: #ffffff;
    }
    .btn-primary:hover:not(:disabled) {
      background: linear-gradient(135deg, #1d4ed8, #1e40af);
      box-shadow: 0 4px 12px rgba(37, 99, 235, 0.3);
    }
    .btn:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }
    .badge {
      display: inline-block;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      font-size: 0.75rem;
      font-weight: 600;
    }
    .badge-success { background: #dcfce7; color: #15803d; }
    .badge-warning { background: #fef3c7; color: #b45309; }
    .alert {
      padding: 0.9rem 1.25rem;
      border-radius: 8px;
      font-size: 0.875rem;
    }
    .alert-success { background: #dcfce7; border: 1px solid #86efac; color: #166534; }
    .alert-danger { background: #fee2e2; border: 1px solid #fca5a5; color: #991b1b; }
    .loading-state {
      display: flex;
      flex-direction: column;
      align-items: center;
      padding: 3rem;
      color: #64748b;
    }
    .spinner {
      width: 36px;
      height: 36px;
      border: 3px solid #e2e8f0;
      border-top-color: #3b82f6;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
      margin-bottom: 1rem;
    }
    @keyframes spin { to { transform: rotate(360deg); } }
  `]
})
export class TaxConfigurationComponent implements OnInit {
  private readonly taxService = inject(TaxService);

  readonly TaxRegime = TaxRegime;
  readonly loading = signal<boolean>(true);
  readonly saving = signal<boolean>(false);
  readonly saveSuccessMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly isGstinValid = signal<boolean>(false);

  formData: UpdateTaxConfigurationRequest = {
    taxRegime: TaxRegime.GST_India,
    taxRegistrationNumber: '',
    registeredCountryCode: 'IN',
    registeredStateCode: '',
    legalName: '',
    tradeName: '',
    panNumber: '',
    isCompositionScheme: false,
    isTaxInclusivePricing: false,
    enableRcm: true,
    acknowledgeCaVerification: true
  };

  readonly indianStates: StateOption[] = [
    { code: '01', name: 'Jammu & Kashmir' },
    { code: '02', name: 'Himachal Pradesh' },
    { code: '03', name: 'Punjab' },
    { code: '04', name: 'Chandigarh' },
    { code: '05', name: 'Uttarakhand' },
    { code: '06', name: 'Haryana' },
    { code: '07', name: 'Delhi' },
    { code: '08', name: 'Rajasthan' },
    { code: '09', name: 'Uttar Pradesh' },
    { code: '10', name: 'Bihar' },
    { code: '19', name: 'West Bengal' },
    { code: '23', name: 'Madhya Pradesh' },
    { code: '24', name: 'Gujarat' },
    { code: '27', name: 'Maharashtra' },
    { code: '29', name: 'Karnataka' },
    { code: '32', name: 'Kerala' },
    { code: '33', name: 'Tamil Nadu' },
    { code: '36', name: 'Telangana' },
    { code: '37', name: 'Andhra Pradesh' }
  ];

  ngOnInit(): void {
    this.loadConfiguration();
  }

  loadConfiguration(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.taxService.getConfiguration().subscribe({
      next: (res) => {
        if (res.data) {
          const c = res.data;
          this.formData = {
            taxRegime: c.taxRegime,
            taxRegistrationNumber: c.taxRegistrationNumber,
            registeredCountryCode: c.registeredCountryCode || 'IN',
            registeredStateCode: c.registeredStateCode,
            legalName: c.legalName,
            tradeName: c.tradeName || '',
            panNumber: c.panNumber || '',
            isCompositionScheme: c.isCompositionScheme,
            isTaxInclusivePricing: c.isTaxInclusivePricing,
            enableRcm: c.enableRcm,
            acknowledgeCaVerification: c.caVerificationAcknowledged
          };
          this.validateGstinPattern(c.taxRegistrationNumber);
        }
        this.loading.set(false);
      },
      error: (err) => {
        this.errorMessage.set(err.error?.message || 'Failed to load tax configuration.');
        this.loading.set(false);
      }
    });
  }

  onRegimeChange(): void {
    if (this.formData.taxRegime !== TaxRegime.GST_India) {
      this.isGstinValid.set(false);
    } else {
      this.validateGstinPattern(this.formData.taxRegistrationNumber);
    }
  }

  onGstinInput(value: string): void {
    if (!value) {
      this.isGstinValid.set(false);
      return;
    }
    const trimmed = value.trim().toUpperCase();
    this.formData.taxRegistrationNumber = trimmed;

    // Auto extract state and PAN for GSTIN
    if (this.formData.taxRegime === TaxRegime.GST_India && trimmed.length >= 2) {
      const stateCode = trimmed.substring(0, 2);
      if (this.indianStates.some(s => s.code === stateCode) && !this.formData.registeredStateCode) {
        this.formData.registeredStateCode = stateCode;
      }
      if (trimmed.length >= 12 && !this.formData.panNumber) {
        this.formData.panNumber = trimmed.substring(2, 12);
      }
    }

    this.validateGstinPattern(trimmed);
  }

  private validateGstinPattern(gstin: string): void {
    if (!gstin || this.formData.taxRegime !== TaxRegime.GST_India) {
      this.isGstinValid.set(false);
      return;
    }
    const regex = /^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$/i;
    this.isGstinValid.set(regex.test(gstin));
  }

  formValid(): boolean {
    return !!(
      this.formData.taxRegistrationNumber.trim() &&
      this.formData.registeredCountryCode.trim() &&
      this.formData.registeredStateCode.trim() &&
      this.formData.legalName.trim()
    );
  }

  saveConfiguration(): void {
    this.saving.set(true);
    this.saveSuccessMessage.set(null);
    this.errorMessage.set(null);

    this.taxService.updateConfiguration(this.formData).subscribe({
      next: (res) => {
        this.saving.set(false);
        this.saveSuccessMessage.set('Tax configuration and statutory profile updated successfully.');
        setTimeout(() => this.saveSuccessMessage.set(null), 4000);
      },
      error: (err) => {
        this.saving.set(false);
        this.errorMessage.set(err.error?.message || 'Failed to update tax configuration.');
      }
    });
  }
}
