export enum ShiftStatus {
  Open = 1,
  Closed = 2
}

export enum PosTransactionStatus {
  Completed = 1,
  Voided = 2,
  Refunded = 3
}

export enum PosPaymentMethod {
  Cash = 1,
  Card = 2,
  UPI = 3,
  LoyaltyPoints = 4,
  StoreCredit = 5
}

export enum PromotionType {
  PercentageDiscount = 1,
  FlatDiscount = 2
}

export interface PosRegister {
  id: string;
  branchId: string;
  registerCode: string;
  name: string;
  defaultWarehouseId: string;
  isActive: boolean;
}

export interface CreatePosRegisterRequest {
  branchId: string;
  registerCode: string;
  name: string;
  defaultWarehouseId: string;
}

export interface PosShift {
  id: string;
  registerId: string;
  registerCode: string;
  cashierUserId: string;
  cashierName: string;
  openingCash: number;
  closingCash?: number;
  expectedClosingCash: number;
  cashDifference: number;
  totalSalesAmount: number;
  totalCashPayments: number;
  totalCardPayments: number;
  totalUpiPayments: number;
  totalLoyaltyRedeemed: number;
  totalStoreCreditPayments: number;
  totalTransactionsCount: number;
  openedAt: string;
  closedAt?: string;
  status: ShiftStatus;
  notes?: string;
}

export interface OpenShiftRequest {
  registerId: string;
  openingCash: number;
  notes?: string;
}

export interface CloseShiftRequest {
  shiftId: string;
  physicalCashCount: number;
  notes?: string;
}

export interface PosZReport {
  shiftId: string;
  registerCode: string;
  cashierName: string;
  openedAt: string;
  closedAt?: string;
  openingCash: number;
  closingCash: number;
  expectedCash: number;
  cashDifference: number;
  totalSales: number;
  cashSales: number;
  cardSales: number;
  upiSales: number;
  loyaltyRedeemed: number;
  totalTax: number;
  transactionCount: number;
  notes?: string;
}

export interface PosProductScan {
  productId: string;
  code: string;
  name: string;
  barcode?: string;
  unitCode: string;
  sellingPrice: number;
  availableStock: number;
  taxRate: number;
  promotionalDiscount: number;
  finalPrice: number;
}

export interface PosPromotion {
  id: string;
  promoCode: string;
  title: string;
  promotionType: PromotionType;
  discountValue: number;
  minimumSpend: number;
  startDate: string;
  endDate: string;
  isActive: boolean;
}

export interface CreatePosPromotionRequest {
  promoCode: string;
  title: string;
  promotionType: PromotionType;
  discountValue: number;
  minimumSpend: number;
  startDate: string;
  endDate: string;
}

export interface CustomerLoyalty {
  customerId: string;
  customerName: string;
  phoneNumber: string;
  pointsBalance: number;
  lifetimePointsEarned: number;
  lifetimePointsRedeemed: number;
}

export interface EnrollLoyaltyRequest {
  customerId: string;
  customerName: string;
  phoneNumber: string;
  initialPoints?: number;
}

export interface CheckoutCartItemRequest {
  productId: string;
  quantity: number;
  unitPrice?: number;
  discountAmount?: number;
}

export interface CheckoutPaymentRequest {
  paymentMethod: PosPaymentMethod;
  amount: number;
  referenceNumber?: string;
}

export interface CheckoutRequest {
  shiftId: string;
  customerId?: string;
  customerName?: string;
  customerPhone?: string;
  promoCode?: string;
  items: CheckoutCartItemRequest[];
  payments: CheckoutPaymentRequest[];
  notes?: string;
}

export interface PosTransactionItem {
  id: string;
  productId: string;
  productCode: string;
  productName: string;
  barcode?: string;
  unitCode: string;
  unitPrice: number;
  quantity: number;
  discountAmount: number;
  taxRate: number;
  taxAmount: number;
  totalPrice: number;
}

export interface PosPayment {
  id: string;
  paymentMethod: PosPaymentMethod;
  amount: number;
  referenceNumber?: string;
  paymentDate: string;
}

export interface PosTransaction {
  id: string;
  receiptNumber: string;
  shiftId: string;
  registerCode: string;
  cashierName: string;
  customerId?: string;
  customerName: string;
  customerPhone?: string;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  grandTotal: number;
  roundedAdjustment: number;
  status: PosTransactionStatus;
  transactionDate: string;
  notes?: string;
  items: PosTransactionItem[];
  payments: PosPayment[];
}
