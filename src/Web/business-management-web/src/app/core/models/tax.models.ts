export enum TaxRegime {
  GST_India = 1,
  VAT_Standard = 2,
  SalesTax_US = 3,
  None = 4
}

export enum HsnSacType {
  HSN = 1,
  SAC = 2
}

export enum GstSupplyType {
  IntraState = 1,
  InterState = 2,
  Export = 3,
  SEZ = 4
}

export interface TenantTaxConfiguration {
  id: string;
  tenantId: string;
  taxRegime: TaxRegime;
  taxRegistrationNumber: string;
  registeredCountryCode: string;
  registeredStateCode: string;
  legalName: string;
  tradeName?: string;
  panNumber?: string;
  isCompositionScheme: boolean;
  isTaxInclusivePricing: boolean;
  enableRcm: boolean;
  caVerificationAcknowledged: boolean;
  createdAt: string;
  updatedAt?: string;
}

export interface UpdateTaxConfigurationRequest {
  taxRegime: TaxRegime;
  taxRegistrationNumber: string;
  registeredCountryCode: string;
  registeredStateCode: string;
  legalName: string;
  tradeName?: string;
  panNumber?: string;
  isCompositionScheme: boolean;
  isTaxInclusivePricing: boolean;
  enableRcm: boolean;
  acknowledgeCaVerification: boolean;
}

export interface TaxRate {
  id: string;
  code: string;
  name: string;
  regime: TaxRegime;
  ratePercent: number;
  cgstRate: number;
  sgstRate: number;
  igstRate: number;
  vatRate: number;
  cessRate: number;
  effectiveFrom: string;
  effectiveTo?: string;
  isActive: boolean;
  isSystem: boolean;
  description?: string;
}

export interface CreateTaxRateRequest {
  code: string;
  name: string;
  regime: TaxRegime;
  ratePercent: number;
  cgstRate: number;
  sgstRate: number;
  igstRate: number;
  effectiveFrom: string;
  effectiveTo?: string;
  vatRate?: number;
  cessRate?: number;
  description?: string;
}

export interface UpdateTaxRateRequest {
  name: string;
  ratePercent: number;
  cgstRate: number;
  sgstRate: number;
  igstRate: number;
  effectiveFrom: string;
  effectiveTo?: string;
  vatRate: number;
  cessRate: number;
  isActive: boolean;
  description?: string;
}

export interface HsnSacCode {
  id: string;
  code: string;
  type: HsnSacType;
  description: string;
  chapter?: string;
  heading?: string;
  defaultTaxRateId?: string;
  defaultRatePercent?: number;
  isReverseChargeDefault: boolean;
  isActive: boolean;
  isSystem: boolean;
}

export interface CreateHsnSacRequest {
  code: string;
  type: HsnSacType;
  description: string;
  chapter?: string;
  heading?: string;
  defaultTaxRateId?: string;
  defaultRatePercent?: number;
  isReverseChargeDefault?: boolean;
}

export interface UpdateHsnSacRequest {
  description: string;
  chapter?: string;
  heading?: string;
  defaultTaxRateId?: string;
  defaultRatePercent?: number;
  isReverseChargeDefault: boolean;
  isActive: boolean;
}

export interface TaxExemptionReason {
  id: string;
  code: string;
  name: string;
  legalReference?: string;
  isActive: boolean;
}

export interface TaxCalculationDetail {
  taxableAmount: number;
  regime: TaxRegime;
  totalRatePercent: number;
  cgstRate: number;
  cgstAmount: number;
  sgstRate: number;
  sgstAmount: number;
  igstRate: number;
  igstAmount: number;
  vatRate: number;
  vatAmount: number;
  cessRate: number;
  cessAmount: number;
  totalTaxAmount: number;
  totalLineAmount: number;
  isInterstate: boolean;
  isReverseCharge: boolean;
  taxPayableByRecipient: boolean;
  hsnCode?: string;
  exemptionReasonCode?: string;
}

export interface HsnTaxSummaryItem {
  hsnCode: string;
  type: HsnSacType;
  description: string;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  cessAmount: number;
  totalTaxAmount: number;
}

export interface DocumentTaxSummary {
  subTotalTaxable: number;
  totalCgst: number;
  totalSgst: number;
  totalIgst: number;
  totalVat: number;
  totalCess: number;
  totalTax: number;
  grandTotal: number;
  isInterstate: boolean;
  hasRcm: boolean;
  hsnBreakdown: HsnTaxSummaryItem[];
}

export interface SimulateTaxRequest {
  taxableAmount: number;
  taxRatePercent: number;
  originStateCode?: string;
  destinationStateCode?: string;
  hsnCode?: string;
  regime?: TaxRegime;
  isReverseCharge?: boolean;
}
