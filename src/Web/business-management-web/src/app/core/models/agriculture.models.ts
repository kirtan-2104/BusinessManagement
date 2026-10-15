export enum SeasonType {
  Kharif = 1,
  Rabi = 2,
  Zaid = 3,
  Spring = 4,
  Summer = 5,
  Autumn = 6
}

export enum CommodityCategory {
  Grains = 1,
  Pulses = 2,
  Oilseeds = 3,
  Spices = 4,
  FruitsAndVegetables = 5,
  CashCrops = 6
}

export enum QualityGrade {
  GradeA = 1,
  GradeB = 2,
  GradeC = 3,
  FAQ = 4,
  Rejected = 5
}

export enum LotStatus {
  Received = 1,
  QualityInspected = 2,
  InStorage = 3,
  Processed = 4,
  Dispatched = 5
}

export enum StorageType {
  DryWarehouse = 1,
  ColdStorage = 2,
  GrainSilo = 3,
  ControlledAtmosphere = 4
}

export enum StorageCondition {
  Optimal = 1,
  Warning = 2,
  Critical = 3
}

export interface CropSeasonDto {
  id: string;
  seasonName: string;
  seasonType: SeasonType;
  year: number;
  startDate: string;
  endDate: string;
  isActive: boolean;
  description?: string;
}

export interface CommodityDto {
  id: string;
  commodityCode: string;
  name: string;
  category: CommodityCategory;
  standardUnit: string;
  moistureTolerancePercentage: number;
  foreignMatterTolerancePercentage: number;
  isPerishable: boolean;
  description?: string;
}

export interface MandiMarketPriceDto {
  id: string;
  mandiMarketName: string;
  state: string;
  commodityId: string;
  commodityName: string;
  qualityGrade: QualityGrade;
  priceDate: string;
  minPricePerQuintal: number;
  maxPricePerQuintal: number;
  modalPricePerQuintal: number;
  arrivalsQuantityMT: number;
}

export interface WeighbridgeTicketDto {
  id: string;
  ticketNumber: string;
  vehicleNumber: string;
  driverName: string;
  grossWeightKg: number;
  tareWeightKg: number;
  netWeightKg: number;
  weighmasterName: string;
  ticketTime: string;
  remarks?: string;
}

export interface HarvestLotDto {
  id: string;
  lotNumber: string;
  cropSeasonId: string;
  cropSeasonName: string;
  commodityId: string;
  commodityName: string;
  farmerPartyId: string;
  farmerName: string;
  harvestDate: string;
  weighbridgeTicketId?: string;
  weighbridgeTicketNumber?: string;
  netWeightKg: number;
  moisturePercentage: number;
  qualityGrade: QualityGrade;
  agreedPricePerKg: number;
  totalProcurementAmount: number;
  status: LotStatus;
  storageBinId?: string;
  storageBinCode?: string;
  qualityInspectorRemarks?: string;
  notes?: string;
}

export interface StorageBinDto {
  id: string;
  facilityName: string;
  binCode: string;
  storageType: StorageType;
  capacityMT: number;
  currentUtilizationMT: number;
  availableCapacityMT: number;
  targetTemperatureCelsius: number;
  targetHumidityPercentage: number;
  isOperational: boolean;
  notes?: string;
}

export interface StorageEnvironmentalLogDto {
  id: string;
  storageBinId: string;
  binCode: string;
  logTimestamp: string;
  recordedTemperatureCelsius: number;
  recordedHumidityPercentage: number;
  conditionStatus: StorageCondition;
  remarks?: string;
}

// Request Models
export interface CreateCropSeasonRequest {
  seasonName: string;
  seasonType: SeasonType;
  year: number;
  startDate: string;
  endDate: string;
  description?: string;
}

export interface UpdateCropSeasonRequest {
  seasonName: string;
  seasonType: SeasonType;
  year: number;
  startDate: string;
  endDate: string;
  description?: string;
}

export interface CreateCommodityRequest {
  commodityCode: string;
  name: string;
  category: CommodityCategory;
  standardUnit: string;
  moistureTolerancePercentage: number;
  foreignMatterTolerancePercentage: number;
  isPerishable: boolean;
  description?: string;
}

export interface UpdateCommodityRequest {
  name: string;
  category: CommodityCategory;
  standardUnit: string;
  moistureTolerancePercentage: number;
  foreignMatterTolerancePercentage: number;
  isPerishable: boolean;
  description?: string;
}

export interface RecordMandiPriceRequest {
  mandiMarketName: string;
  state: string;
  commodityId: string;
  qualityGrade: QualityGrade;
  priceDate: string;
  minPricePerQuintal: number;
  maxPricePerQuintal: number;
  modalPricePerQuintal: number;
  arrivalsQuantityMT: number;
}

export interface CreateWeighbridgeTicketRequest {
  vehicleNumber: string;
  driverName: string;
  grossWeightKg: number;
  tareWeightKg: number;
  weighmasterName: string;
  ticketTime: string;
  remarks?: string;
}

export interface UpdateTareWeightRequest {
  tareWeightKg: number;
}

export interface CreateHarvestLotRequest {
  cropSeasonId: string;
  commodityId: string;
  farmerPartyId: string;
  farmerName: string;
  harvestDate: string;
  netWeightKg: number;
  agreedPricePerKg: number;
  moisturePercentage?: number;
  qualityGrade?: QualityGrade;
  weighbridgeTicketId?: string | null;
  notes?: string | null;
}

export interface InspectHarvestLotRequest {
  moisturePercentage: number;
  qualityGrade: QualityGrade;
  qualityInspectorRemarks?: string | null;
}

export interface AllocateHarvestLotStorageRequest {
  storageBinId: string;
}

export interface CreateStorageBinRequest {
  facilityName: string;
  binCode: string;
  storageType: StorageType;
  capacityMT: number;
  targetTemperatureCelsius: number;
  targetHumidityPercentage: number;
  notes?: string;
}

export interface UpdateStorageTargetsRequest {
  targetTemperatureCelsius: number;
  targetHumidityPercentage: number;
}

export interface LogStorageEnvironmentRequest {
  storageBinId: string;
  logTimestamp: string;
  recordedTemperatureCelsius: number;
  recordedHumidityPercentage: number;
  conditionStatus: StorageCondition;
  remarks?: string;
}
