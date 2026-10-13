export enum SalesOrderStatus {
  Draft = 1,
  Confirmed = 2,
  PartiallyDelivered = 3,
  Delivered = 4,
  PartiallyInvoiced = 5,
  Invoiced = 6,
  Cancelled = 7
}

export enum DeliveryStatus {
  Draft = 1,
  Dispatched = 2,
  Cancelled = 3
}

export enum SalesInvoiceStatus {
  Draft = 1,
  Posted = 2,
  PartiallyPaid = 3,
  Paid = 4,
  Cancelled = 5
}

export enum SalesReturnStatus {
  Draft = 1,
  Completed = 2,
  Cancelled = 3
}

export enum PaymentMethod {
  BankTransfer = 1,
  Cash = 2,
  Cheque = 3,
  UPI = 4
}

// Sales Orders
export interface SalesOrderItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  orderedQty: number;
  deliveredQty: number;
  invoicedQty: number;
  unitCode: string;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  lineTotalBeforeTax: number;
  taxAmount: number;
  lineTotal: number;
}

export interface SalesOrder {
  id: string;
  branchId: string;
  branchName?: string;
  customerId: string;
  customerName?: string;
  orderNumber: string;
  orderDate: string;
  deliveryDate?: string;
  currency: string;
  status: SalesOrderStatus;
  statusName: string;
  subTotal: number;
  totalTaxAmount: number;
  totalAmount: number;
  notes?: string;
  cancellationReason?: string;
  createdAt: string;
  createdBy: string;
  items: SalesOrderItem[];
}

export interface CreateSalesOrderItemRequest {
  productId: string;
  orderedQty: number;
  unitCode: string;
  unitPrice: number;
  discountPercent?: number;
  taxPercent?: number;
  secondaryQty?: number;
  secondaryUnitCode?: string;
}

export interface CreateSalesOrderRequest {
  branchId: string;
  customerId: string;
  orderDate: string;
  deliveryDate?: string;
  currency?: string;
  notes?: string;
  items: CreateSalesOrderItemRequest[];
}

export interface CustomerCreditStatus {
  customerId: string;
  customerName: string;
  creditLimit: number;
  totalOutstanding: number;
  pendingOrdersTotal: number;
  totalExposure: number;
  availableCredit: number;
  isLimitExceeded: boolean;
}

// Delivery Notes (Dispatch Challans)
export interface DeliveryNoteItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  dispatchedQty: number;
  unitCode: string;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

export interface DeliveryNote {
  id: string;
  branchId: string;
  branchName?: string;
  warehouseId: string;
  warehouseName?: string;
  customerId: string;
  customerName?: string;
  salesOrderId?: string;
  salesOrderNumber?: string;
  deliveryNumber: string;
  deliveryDate: string;
  status: DeliveryStatus;
  statusName: string;
  vehicleNumber?: string;
  transporterName?: string;
  dispatchedBy?: string;
  dispatchedAt?: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: DeliveryNoteItem[];
}

export interface CreateDeliveryNoteItemRequest {
  productId: string;
  dispatchedQty: number;
  unitCode: string;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

export interface CreateDeliveryNoteRequest {
  branchId: string;
  warehouseId: string;
  customerId: string;
  deliveryDate: string;
  salesOrderId?: string;
  vehicleNumber?: string;
  transporterName?: string;
  notes?: string;
  items: CreateDeliveryNoteItemRequest[];
}

// Sales Invoices
export interface SalesInvoiceItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  quantity: number;
  unitCode: string;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
  unitPrice: number;
  discountPercent: number;
  taxPercent: number;
  hsnCode?: string;
  taxableAmount: number;
  cgstRate: number;
  cgstAmount: number;
  sgstRate: number;
  sgstAmount: number;
  igstRate: number;
  igstAmount: number;
  lineTotal: number;
}

export interface SalesInvoice {
  id: string;
  branchId: string;
  branchName?: string;
  customerId: string;
  customerName?: string;
  salesOrderId?: string;
  salesOrderNumber?: string;
  deliveryNoteId?: string;
  deliveryNumber?: string;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string;
  currency: string;
  placeOfSupplyStateCode: string;
  customerGstNumber?: string;
  isInterState: boolean;
  subTotal: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  totalAmount: number;
  paidAmount: number;
  outstandingBalance: number;
  status: SalesInvoiceStatus;
  statusName: string;
  postedAt?: string;
  postedBy?: string;
  notes?: string;
  cancellationReason?: string;
  createdAt: string;
  createdBy: string;
  items: SalesInvoiceItem[];
}

export interface CreateSalesInvoiceItemRequest {
  productId: string;
  quantity: number;
  unitCode: string;
  unitPrice: number;
  discountPercent?: number;
  taxPercent?: number;
  secondaryQuantity?: number;
  secondaryUnitCode?: string;
}

export interface CreateSalesInvoiceRequest {
  branchId: string;
  customerId: string;
  invoiceDate: string;
  dueDate: string;
  salesOrderId?: string;
  deliveryNoteId?: string;
  currency?: string;
  notes?: string;
  items: CreateSalesInvoiceItemRequest[];
}

// Customer Receipts
export interface CustomerReceiptAllocation {
  id: string;
  salesInvoiceId: string;
  invoiceNumber?: string;
  allocatedAmount: number;
}

export interface CustomerReceipt {
  id: string;
  branchId: string;
  branchName?: string;
  customerId: string;
  customerName?: string;
  receiptNumber: string;
  receiptDate: string;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  currency: string;
  paymentMethod: PaymentMethod;
  paymentMethodName: string;
  referenceNumber?: string;
  notes?: string;
  isReversed: boolean;
  reversalReason?: string;
  reversedAt?: string;
  reversedBy?: string;
  createdAt: string;
  createdBy: string;
  allocations: CustomerReceiptAllocation[];
}

export interface CustomerReceiptAllocationRequest {
  salesInvoiceId: string;
  allocatedAmount: number;
}

export interface CreateCustomerReceiptRequest {
  branchId: string;
  customerId: string;
  receiptDate: string;
  amount: number;
  paymentMethod: PaymentMethod;
  currency?: string;
  referenceNumber?: string;
  notes?: string;
  allocations?: CustomerReceiptAllocationRequest[];
}

// Sales Returns
export interface SalesReturnItem {
  id: string;
  productId: string;
  productName?: string;
  productCode?: string;
  returnQty: number;
  unitCode: string;
  unitPrice: number;
  taxPercent: number;
  creditAmount: number;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

export interface SalesReturn {
  id: string;
  branchId: string;
  branchName?: string;
  warehouseId: string;
  warehouseName?: string;
  customerId: string;
  customerName?: string;
  salesInvoiceId?: string;
  salesInvoiceNumber?: string;
  deliveryNoteId?: string;
  deliveryNumber?: string;
  returnNumber: string;
  returnDate: string;
  status: SalesReturnStatus;
  statusName: string;
  subTotal: number;
  totalTaxAmount: number;
  totalCreditAmount: number;
  reason: string;
  notes?: string;
  createdAt: string;
  createdBy: string;
  items: SalesReturnItem[];
}

export interface CreateSalesReturnItemRequest {
  productId: string;
  returnQty: number;
  unitCode: string;
  unitPrice: number;
  taxPercent?: number;
  secondaryQty?: number;
  secondaryUnitCode?: string;
  batchNumber?: string;
}

export interface CreateSalesReturnRequest {
  branchId: string;
  warehouseId: string;
  customerId: string;
  returnDate: string;
  reason: string;
  salesInvoiceId?: string;
  deliveryNoteId?: string;
  notes?: string;
  items: CreateSalesReturnItemRequest[];
}
