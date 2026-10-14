export enum BomStatus {
  Draft = 1,
  Active = 2,
  Deprecated = 3
}

export enum ProductionOrderStatus {
  Draft = 1,
  Released = 2,
  InProgress = 3,
  Completed = 4,
  Cancelled = 5
}

export interface BomItem {
  id: string;
  rawMaterialProductId: string;
  rawMaterialProductCode: string;
  rawMaterialProductName: string;
  quantityPerBatch: number;
  unitCode: string;
  scrapPercent: number;
  estimatedUnitCost: number;
  effectiveQuantityPerBatch: number;
  lineCost: number;
}

export interface Bom {
  id: string;
  finishedGoodProductId: string;
  finishedGoodProductCode: string;
  finishedGoodProductName: string;
  bomCode: string;
  name: string;
  outputQuantity: number;
  unitCode: string;
  laborCostPerBatch: number;
  overheadCostPerBatch: number;
  totalBatchCost: number;
  unitCost: number;
  status: BomStatus;
  notes?: string;
  items: BomItem[];
}

export interface CreateBomItemRequest {
  rawMaterialProductId: string;
  quantityPerBatch: number;
  unitCode: string;
  scrapPercent: number;
  estimatedUnitCost: number;
}

export interface CreateBomRequest {
  finishedGoodProductId: string;
  bomCode: string;
  name: string;
  outputQuantity: number;
  unitCode: string;
  laborCostPerBatch: number;
  overheadCostPerBatch: number;
  items: CreateBomItemRequest[];
  notes?: string;
}

export interface ProductionOrder {
  id: string;
  orderNumber: string;
  bomId: string;
  bomCode: string;
  bomName?: string;
  finishedGoodProductId: string;
  finishedGoodProductCode: string;
  finishedGoodProductName: string;
  plannedQuantity: number;
  completedQuantity: number;
  scrappedQuantity: number;
  unitCode: string;
  status: ProductionOrderStatus;
  sourceRawWarehouseId: string;
  sourceRawWarehouseName?: string;
  targetFinishedWarehouseId: string;
  targetFinishedWarehouseName?: string;
  scheduledStartDate: string;
  scheduledEndDate: string;
  actualStartDate?: string;
  actualEndDate?: string;
  notes?: string;
  materialCost?: number;
  laborCost?: number;
  overheadCost?: number;
  totalActualCost?: number;
  calculatedUnitCost?: number;
}

export interface CreateProductionOrderRequest {
  bomId: string;
  plannedQuantity: number;
  sourceRawWarehouseId: string;
  targetFinishedWarehouseId: string;
  scheduledStartDate: string;
  scheduledEndDate: string;
  notes?: string;
}

export interface IssueMaterialItemRequest {
  rawMaterialProductId: string;
  quantityIssued: number;
  unitCost: number;
}

export interface IssueMaterialsRequest {
  items: IssueMaterialItemRequest[];
  notes?: string;
}

export interface ProductionIssueItem {
  id: string;
  rawMaterialProductId: string;
  rawMaterialProductName: string;
  quantityIssued: number;
  unitCost: number;
  totalCost: number;
}

export interface ProductionIssue {
  id: string;
  issueNumber: string;
  productionOrderId: string;
  issuedDate: string;
  notes?: string;
  items: ProductionIssueItem[];
  totalCost: number;
}

export interface CompleteProductionRequest {
  completedQuantity: number;
  scrappedQuantity: number;
  notes?: string;
}

export interface ProductionReceipt {
  id: string;
  receiptNumber: string;
  productionOrderId: string;
  receiptDate: string;
  completedQuantity: number;
  scrappedQuantity: number;
  unitCost: number;
  totalCost: number;
  notes?: string;
}

export interface ProductionCostSheet {
  orderId: string;
  orderNumber: string;
  finishedGoodProductName: string;
  plannedQuantity: number;
  completedQuantity: number;
  totalRawMaterialCost: number;
  totalLaborCost: number;
  totalOverheadCost: number;
  totalProductionCost: number;
  actualUnitCost: number;
  standardUnitCost: number;
  costVariance: number;
}
