export enum PurchaseOrderStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  PartiallyReceived = 4,
  Received = 5,
  Cancelled = 6
}

export enum GoodsReceiptStatus {
  Draft = 1,
  Inspected = 2,
  Posted = 3,
  Cancelled = 4
}

export enum PurchaseBillStatus {
  Draft = 1,
  Posted = 2,
  PartiallyPaid = 3,
  Paid = 4,
  Cancelled = 5
}

export enum PaymentMethod {
  BankTransfer = 1,
  Cash = 2,
  Cheque = 3,
  UPI = 4
}

// Purchase Orders
export interface PurchaseOrderItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  orderedQty: number;
  receivedQty: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  lineTotalBeforeTax: number;
  taxAmount: number;
  lineTotal: number;
}

export interface PurchaseOrder {
  id: string;
  branchId: string;
  branchName?: string;
  supplierId: string;
  supplierName?: string;
  orderNumber: string;
  orderDate: string;
  expectedDeliveryDate?: string;
  currency: string;
  status: PurchaseOrderStatus;
  statusName: string;
  subTotal: number;
  totalTaxAmount: number;
  totalAmount: number;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: PurchaseOrderItem[];
}

export interface CreatePurchaseOrderItemRequest {
  productId: string;
  orderedQty: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
}

export interface CreatePurchaseOrderRequest {
  branchId: string;
  supplierId: string;
  orderDate: string;
  expectedDeliveryDate?: string;
  currency?: string;
  notes?: string;
  items: CreatePurchaseOrderItemRequest[];
}

// Goods Receipts
export interface GoodsReceiptItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  receivedQty: number;
  unitCode: string;
  receivedBags?: number;
  batchNumber?: string;
  remarks?: string;
}

export interface GoodsReceipt {
  id: string;
  branchId: string;
  branchName?: string;
  warehouseId: string;
  warehouseName?: string;
  supplierId: string;
  supplierName?: string;
  purchaseOrderId?: string;
  purchaseOrderNumber?: string;
  grnNumber: string;
  receivedDate: string;
  challanNumber?: string;
  vehicleNumber?: string;
  status: GoodsReceiptStatus;
  statusName: string;
  inspectedBy?: string;
  inspectionNotes?: string;
  postedAt?: string;
  postedBy?: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: GoodsReceiptItem[];
}

export interface CreateGoodsReceiptItemRequest {
  productId: string;
  receivedQty: number;
  unitCode: string;
  receivedBags?: number;
  batchNumber?: string;
  remarks?: string;
}

export interface CreateGoodsReceiptRequest {
  branchId: string;
  warehouseId: string;
  supplierId: string;
  receivedDate: string;
  purchaseOrderId?: string;
  challanNumber?: string;
  vehicleNumber?: string;
  notes?: string;
  items: CreateGoodsReceiptItemRequest[];
}

export interface InspectGoodsReceiptRequest {
  inspectedBy: string;
  inspectionNotes?: string;
}

// Purchase Bills
export interface PurchaseBillItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  quantity: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  lineTotalBeforeTax: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  lineTotal: number;
}

export interface PurchaseBill {
  id: string;
  branchId: string;
  branchName?: string;
  supplierId: string;
  supplierName?: string;
  goodsReceiptNoteId?: string;
  goodsReceiptNumber?: string;
  purchaseOrderId?: string;
  purchaseOrderNumber?: string;
  billNumber: string;
  supplierInvoiceNumber: string;
  billDate: string;
  dueDate: string;
  currency: string;
  status: PurchaseBillStatus;
  statusName: string;
  subTotal: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  totalAmount: number;
  paidAmount: number;
  balanceDue: number;
  postedAt?: string;
  postedBy?: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: PurchaseBillItem[];
}

export interface CreatePurchaseBillItemRequest {
  productId: string;
  quantity: number;
  unitCode: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
}

export interface CreatePurchaseBillRequest {
  branchId: string;
  supplierId: string;
  supplierInvoiceNumber: string;
  billDate: string;
  dueDate: string;
  goodsReceiptNoteId?: string;
  purchaseOrderId?: string;
  currency?: string;
  notes?: string;
  items: CreatePurchaseBillItemRequest[];
}

// Supplier Payments
export interface PaymentAllocation {
  id: string;
  purchaseBillId: string;
  billNumber?: string;
  supplierInvoiceNumber?: string;
  allocatedAmount: number;
}

export interface SupplierPayment {
  id: string;
  branchId: string;
  branchName?: string;
  supplierId: string;
  supplierName?: string;
  paymentNumber: string;
  paymentDate: string;
  amount: number;
  currency: string;
  paymentMethod: PaymentMethod;
  paymentMethodName: string;
  referenceNumber?: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  allocations: PaymentAllocation[];
}

export interface PaymentAllocationInput {
  purchaseBillId: string;
  allocatedAmount: number;
}

export interface CreateSupplierPaymentRequest {
  branchId: string;
  supplierId: string;
  paymentDate: string;
  amount: number;
  paymentMethod: PaymentMethod;
  currency?: string;
  referenceNumber?: string;
  notes?: string;
  allocations: PaymentAllocationInput[];
}
