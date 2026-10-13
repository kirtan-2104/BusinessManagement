export enum MovementType {
  PurchaseReceipt = 1,
  SalesIssue = 2,
  TransferIn = 3,
  TransferOut = 4,
  Adjustment = 5,
  OpeningBalance = 6,
  Return = 7
}

export enum TransferStatus {
  Completed = 1,
  Cancelled = 2
}

export enum AdjustmentStatus {
  Completed = 1,
  Cancelled = 2
}

export enum AdjustmentReason {
  PhysicalCountDiscrepancy = 1,
  Damage = 2,
  Shrinkage = 3,
  QualityDegradation = 4,
  FoundStock = 5,
  Expired = 6,
  Other = 7
}

export interface StockMovement {
  id: string;
  warehouseId: string;
  warehouseName?: string;
  productId: string;
  productName?: string;
  productCode?: string;
  movementType: MovementType;
  movementTypeName: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  unitCost: number;
  batchNumber?: string;
  referenceType: string;
  referenceId: string;
  referenceNumber: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
}

export interface ProductStockSummary {
  productId: string;
  productCode: string;
  productName: string;
  categoryId?: string;
  categoryName?: string;
  warehouseId: string;
  warehouseName: string;
  branchName?: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  purchasePrice: number;
  totalValuation: number;
}

export interface StockLedgerEntry {
  id: string;
  movementDate: string;
  movementType: MovementType;
  movementTypeName: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
  referenceType: string;
  referenceId: string;
  referenceNumber: string;
  runningBalance: number;
  unitCost: number;
  notes?: string;
  createdAt: string;
  createdBy: string;
}

export interface StockLedgerReport {
  warehouseId: string;
  warehouseName: string;
  productId: string;
  productName: string;
  productCode: string;
  unitCode: string;
  openingBalance: number;
  closingBalance: number;
  entries: StockLedgerEntry[];
}

export interface StockReconciliationItem {
  warehouseId: string;
  warehouseName: string;
  productId: string;
  productCode: string;
  productName: string;
  unitCode: string;
  openingBalance: number;
  purchaseReceipts: number;
  transfersIn: number;
  transfersOut: number;
  adjustments: number;
  salesIssues: number;
  returns: number;
  calculatedStock: number;
  valuation: number;
}

export interface StockReconciliationReport {
  asOfDate: string;
  warehouseId?: string;
  warehouseName?: string;
  totalInventoryValuation: number;
  items: StockReconciliationItem[];
}

// --- Transfers ---
export interface WarehouseTransferItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

export interface WarehouseTransfer {
  id: string;
  transferNumber: string;
  sourceWarehouseId: string;
  sourceWarehouseName?: string;
  destinationWarehouseId: string;
  destinationWarehouseName?: string;
  transferDate: string;
  status: TransferStatus;
  statusName: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: WarehouseTransferItem[];
}

export interface CreateWarehouseTransferItemRequest {
  productId: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

export interface CreateWarehouseTransferRequest {
  sourceWarehouseId: string;
  destinationWarehouseId: string;
  transferDate: string;
  notes?: string;
  items: CreateWarehouseTransferItemRequest[];
}

// --- Adjustments ---
export interface StockAdjustmentItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  quantityChange: number;
  unitCode: string;
  secondaryQuantityChange?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
  unitCost: number;
  lineNotes?: string;
}

export interface StockAdjustment {
  id: string;
  adjustmentNumber: string;
  warehouseId: string;
  warehouseName?: string;
  adjustmentDate: string;
  reason: AdjustmentReason;
  reasonName: string;
  reasonDetails?: string;
  status: AdjustmentStatus;
  statusName: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: StockAdjustmentItem[];
}

export interface CreateStockAdjustmentItemRequest {
  productId: string;
  quantityChange: number;
  unitCode: string;
  secondaryQuantityChange?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
  unitCost: number;
  lineNotes?: string;
}

export interface CreateStockAdjustmentRequest {
  warehouseId: string;
  adjustmentDate: string;
  reason: AdjustmentReason;
  reasonDetails?: string;
  notes?: string;
  items: CreateStockAdjustmentItemRequest[];
}

// --- Opening Balance ---
export interface RecordOpeningBalanceRequest {
  warehouseId: string;
  productId: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
  unitCost: number;
  asOfDate?: string;
  notes?: string;
}
