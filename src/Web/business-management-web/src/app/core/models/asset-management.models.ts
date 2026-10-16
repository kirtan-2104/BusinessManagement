// ─── Enums ────────────────────────────────────────────────────────────────────

export enum AssetCategory { Land = 0, Building = 1, Plant = 2, Machinery = 3, Furniture = 4, Vehicle = 5, Computer = 6, Software = 7, Other = 8 }
export enum AssetStatus { Active = 0, Disposed = 1, UnderMaintenance = 2, Scrapped = 3, Impaired = 4, Transferred = 5 }
export enum AssetCondition { New = 0, Good = 1, Fair = 2, Poor = 3 }
export enum DepreciationMethod { StraightLine = 0, WrittenDownValue = 1, UnitsOfProduction = 2, DoubleDeclining = 3 }
export enum MaintenanceType { Preventive = 0, Corrective = 1, Predictive = 2, Emergency = 3 }
export enum MaintenanceStatus { Scheduled = 0, InProgress = 1, Completed = 2, Cancelled = 3 }
export enum DisposalType { Sale = 0, Scrap = 1, Donation = 2, WriteOff = 3, Exchange = 4 }
export enum DisposalStatus { Pending = 0, Approved = 1, Completed = 2 }
export enum InsurancePolicyStatus { Active = 0, Expired = 1, Renewed = 2, Cancelled = 3 }

// ─── Asset Models ─────────────────────────────────────────────────────────────

export interface AssetDto {
  id: string;
  assetCode: string;
  name: string;
  category: AssetCategory;
  locationName?: string;
  departmentName?: string;
  custodianName?: string;
  purchaseCost: number;
  totalCost: number;
  accumulatedDepreciation: number;
  netBookValue: number;
  depreciationMethod: DepreciationMethod;
  depreciationRate: number;
  salvageValue: number;
  status: AssetStatus;
  condition: AssetCondition;
  isFullyDepreciated: boolean;
  purchaseDate: string;
  depreciationStartDate: string;
}

export interface RegisterAssetRequest {
  assetCode: string;
  name: string;
  description?: string;
  category: AssetCategory;
  subCategory?: string;
  locationName?: string;
  departmentName?: string;
  custodianName?: string;
  purchaseDate: string;
  purchaseCost: number;
  additionalCost?: number;
  serialNumber?: string;
  modelNumber?: string;
  manufacturerName?: string;
  warrantyExpiry?: string;
  depreciationMethod: DepreciationMethod;
  depreciationRate: number;
  usefulLifeMonths?: number;
  salvageValue: number;
  depreciationStartDate: string;
  invoiceNumber?: string;
  invoiceDate?: string;
  supplierName?: string;
}

export interface UpdateAssetLocationRequest {
  locationId?: string;
  locationName?: string;
  departmentId?: string;
  departmentName?: string;
  custodianEmployeeId?: string;
  custodianName?: string;
}

// ─── Depreciation Models ──────────────────────────────────────────────────────

export interface RunDepreciationRequest {
  year: number;
  month: number;
  assetIds?: string[];
}

export interface DepreciationLedgerDto {
  fixedAssetId: string;
  assetCode: string;
  assetName: string;
  year: number;
  month: number;
  depreciationAmount: number;
  accumulatedDepreciation: number;
  netBookValue: number;
  postedAt: string;
}

// ─── Maintenance Models ───────────────────────────────────────────────────────

export interface ScheduleMaintenanceRequest {
  fixedAssetId: string;
  maintenanceNumber: string;
  type: MaintenanceType;
  scheduledDate: string;
  vendorName?: string;
  estimatedCost?: number;
  workOrderNumber?: string;
  description?: string;
}

export interface CompleteMaintenanceRequest {
  actualCost: number;
  completionNotes: string;
  nextMaintenanceDue?: string;
}

export interface MaintenanceDto {
  id: string;
  maintenanceNumber: string;
  fixedAssetId: string;
  type: MaintenanceType;
  status: MaintenanceStatus;
  scheduledDate: string;
  completedDate?: string;
  estimatedCost?: number;
  actualCost?: number;
  vendorName?: string;
  nextMaintenanceDue?: string;
}

// ─── Insurance Models ─────────────────────────────────────────────────────────

export interface AddInsurancePolicyRequest {
  fixedAssetId: string;
  policyNumber: string;
  insurerName: string;
  policyType: string;
  sumInsured: number;
  annualPremium: number;
  policyStartDate: string;
  policyEndDate: string;
}

export interface InsurancePolicyDto {
  id: string;
  policyNumber: string;
  insurerName: string;
  policyType: string;
  sumInsured: number;
  annualPremium: number;
  policyStartDate: string;
  policyEndDate: string;
  status: InsurancePolicyStatus;
  daysToExpiry: number;
}

// ─── Disposal Models ──────────────────────────────────────────────────────────

export interface InitiateDisposalRequest {
  fixedAssetId: string;
  disposalNumber: string;
  disposalType: DisposalType;
  disposalDate: string;
  saleProceeds?: number;
  scrapValue?: number;
  buyerName?: string;
  buyerContact?: string;
  remarks?: string;
}

export interface DisposalDto {
  id: string;
  disposalNumber: string;
  fixedAssetId: string;
  assetCode: string;
  disposalType: DisposalType;
  status: DisposalStatus;
  disposalDate: string;
  netBookValueAtDisposal: number;
  saleProceeds?: number;
  gainOrLossOnDisposal: number;
  buyerName?: string;
}
