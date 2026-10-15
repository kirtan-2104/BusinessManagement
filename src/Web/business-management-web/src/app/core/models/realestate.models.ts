export enum PropertyType {
  Commercial = 1,
  Residential = 2,
  Industrial = 3,
  MixedUse = 4,
  Land = 5
}

export enum UnitType {
  Office = 1,
  RetailShop = 2,
  Apartment = 3,
  Warehouse = 4,
  ParkingBay = 5
}

export enum UnitStatus {
  Available = 1,
  Occupied = 2,
  Reserved = 3,
  UnderMaintenance = 4
}

export enum LeaseStatus {
  Draft = 1,
  Active = 2,
  Terminated = 3,
  Expired = 4
}

export enum MaintenancePriority {
  Low = 1,
  Medium = 2,
  High = 3,
  Emergency = 4
}

export enum MaintenanceStatus {
  Reported = 1,
  InProgress = 2,
  Completed = 3,
  Cancelled = 4
}

export enum UtilityType {
  Electricity = 1,
  Water = 2,
  Gas = 3,
  Internet = 4,
  HVAC = 5
}

export interface PropertyUnitDto {
  id: string;
  propertyId: string;
  unitNumber: string;
  floorNumber: number;
  unitType: UnitType;
  areaSqFt: number;
  baseRentAmount: number;
  status: UnitStatus;
  currentTenantPartyId?: string;
  currentTenantName?: string;
  currentLeaseId?: string;
  notes?: string;
}

export interface PropertyDto {
  id: string;
  propertyCode: string;
  name: string;
  type: PropertyType;
  address: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  totalAreaSqFt: number;
  notes?: string;
  totalUnits: number;
  occupiedUnits: number;
  occupancyRatePercentage: number;
  units: PropertyUnitDto[];
}

export interface CreatePropertyUnitRequest {
  unitNumber: string;
  floorNumber: number;
  unitType: UnitType;
  areaSqFt: number;
  baseRentAmount: number;
  notes?: string;
}

export interface CreatePropertyRequest {
  propertyCode: string;
  name: string;
  type: PropertyType;
  address: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  totalAreaSqFt: number;
  notes?: string;
  units?: CreatePropertyUnitRequest[];
}

export interface UpdatePropertyUnitRequest {
  unitNumber: string;
  floorNumber: number;
  unitType: UnitType;
  areaSqFt: number;
  baseRentAmount: number;
  notes?: string;
}

export interface UpdatePropertyRequest {
  name: string;
  type: PropertyType;
  address: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  totalAreaSqFt: number;
  notes?: string;
}

export interface RentScheduleItemDto {
  id: string;
  leaseId: string;
  dueDate: string;
  periodStartDate: string;
  periodEndDate: string;
  rentAmount: number;
  utilityAmount: number;
  maintenanceAmount: number;
  totalAmount: number;
  isInvoiced: boolean;
  salesInvoiceId?: string;
  paidAmount: number;
}

export interface LeaseAgreementDto {
  id: string;
  leaseNumber: string;
  propertyId: string;
  propertyName: string;
  unitId: string;
  unitNumber: string;
  tenantPartyId: string;
  tenantName: string;
  startDate: string;
  endDate: string;
  monthlyRentAmount: number;
  securityDepositAmount: number;
  depositReceived: boolean;
  escalationPercentage: number;
  billingCycleDay: number;
  status: LeaseStatus;
  notes?: string;
  terminationDate?: string;
  terminationReason?: string;
  scheduleItems: RentScheduleItemDto[];
}

export interface CreateLeaseRequest {
  propertyId: string;
  unitId: string;
  tenantPartyId: string;
  tenantName: string;
  startDate: string;
  endDate: string;
  monthlyRentAmount: number;
  securityDepositAmount: number;
  depositReceived: boolean;
  escalationPercentage: number;
  billingCycleDay: number;
  notes?: string;
}

export interface TerminateLeaseRequest {
  terminationDate: string;
  reason?: string;
}

export interface GenerateRentRollRequest {
  dueUpToDate: string;
  specificLeaseIds?: string[];
}

export interface RentRollGenerationResultDto {
  generatedInvoicesCount: number;
  totalBilledAmount: number;
  invoiceIds: string[];
  summaryMemo: string;
}

export interface MaintenanceRequestDto {
  id: string;
  ticketNumber: string;
  propertyId: string;
  propertyName: string;
  unitId: string;
  unitNumber: string;
  tenantPartyId?: string;
  tenantName?: string;
  title: string;
  description: string;
  priority: MaintenancePriority;
  status: MaintenanceStatus;
  reportedDate: string;
  completedDate?: string;
  estimatedCost: number;
  actualCost: number;
  isBilledToTenant: boolean;
  resolutionNotes?: string;
}

export interface CreateMaintenanceRequest {
  propertyId: string;
  unitId: string;
  title: string;
  description: string;
  priority: MaintenancePriority;
  tenantPartyId?: string;
  tenantName?: string;
  estimatedCost: number;
  isBilledToTenant: boolean;
}

export interface UpdateMaintenanceStatusRequest {
  status: MaintenanceStatus;
  actualCost?: number;
  resolutionNotes?: string;
}

export interface UtilityMeterReadingDto {
  id: string;
  propertyId: string;
  propertyName: string;
  unitId: string;
  unitNumber: string;
  utilityType: UtilityType;
  meterIdentifier: string;
  readingDate: string;
  previousReading: number;
  currentReading: number;
  consumptionUnits: number;
  ratePerUnit: number;
  totalUtilityCost: number;
  isInvoiced: boolean;
  salesInvoiceId?: string;
}

export interface LogUtilityReadingRequest {
  propertyId: string;
  unitId: string;
  utilityType: UtilityType;
  readingDate: string;
  previousReading: number;
  currentReading: number;
  ratePerUnit: number;
}
