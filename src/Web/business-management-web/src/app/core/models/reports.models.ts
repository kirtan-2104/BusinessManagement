export interface KpiSummary {
  totalRevenue: number;
  totalPurchases: number;
  grossProfit: number;
  grossProfitMarginPercent: number;
  stockValuation: number;
  totalReceivables: number;
  overdueReceivables: number;
  totalPayables: number;
  overduePayables: number;
  totalExpenses: number;
  netCashFlow: number;
}

export interface MonthlyTrend {
  month: string;
  year: number;
  monthNumber: number;
  salesRevenue: number;
  purchaseSpend: number;
  operatingExpenses: number;
  netProfit: number;
}

export interface TopProduct {
  productId: string;
  productCode: string;
  productName: string;
  quantitySold: number;
  unitCode: string;
  revenue: number;
}

export interface TopCustomer {
  customerId: string;
  customerCode: string;
  customerName: string;
  invoicesCount: number;
  totalBilled: number;
  outstandingBalance: number;
}

export interface LowStockAlert {
  productId: string;
  productCode: string;
  productName: string;
  unitCode: string;
  currentStock: number;
  reorderLevel: number;
  shortage: number;
}

export interface OwnerDashboard {
  kpis: KpiSummary;
  monthlyTrends: MonthlyTrend[];
  topProducts: TopProduct[];
  topCustomers: TopCustomer[];
  lowStockAlerts: LowStockAlert[];
  generatedAt: string;
  period: string;
}

export interface StockValuationItem {
  productId: string;
  productCode: string;
  productName: string;
  categoryName?: string;
  baseUnit: string;
  currentStock: number;
  averageCost: number;
  totalValuation: number;
  reorderLevel: number;
  status: 'Optimal' | 'LowStock' | 'OutOfStock' | string;
}

export interface StockValuationReport {
  totalUniqueProducts: number;
  totalQuantity: number;
  totalValuation: number;
  lowStockCount: number;
  outOfStockCount: number;
  items: StockValuationItem[];
}

export interface CustomerSalesSummary {
  customerId: string;
  customerName: string;
  customerGstNumber?: string;
  invoicesCount: number;
  subTotal: number;
  taxAmount: number;
  totalBilled: number;
  paidAmount: number;
  outstandingBalance: number;
}

export interface ProductSalesSummary {
  productId: string;
  productCode: string;
  productName: string;
  quantitySold: number;
  unitCode: string;
  totalTaxableAmount: number;
  totalTax: number;
  totalSalesAmount: number;
}

export interface SalesReport {
  grossSales: number;
  totalDiscounts: number;
  netTaxableSales: number;
  totalTax: number;
  totalInvoiced: number;
  invoiceCount: number;
  averageOrderValue: number;
  estimatedCost: number;
  estimatedGrossProfit: number;
  estimatedMarginPercent: number;
  customers: CustomerSalesSummary[];
  products: ProductSalesSummary[];
}

export interface SupplierPurchaseSummary {
  supplierId: string;
  supplierName: string;
  supplierGstNumber?: string;
  billCount: number;
  subTotal: number;
  taxAmount: number;
  totalBilled: number;
  paidAmount: number;
  balanceDue: number;
}

export interface PurchaseReport {
  grossPurchases: number;
  totalDiscounts: number;
  netTaxablePurchases: number;
  totalTax: number;
  totalBilled: number;
  billCount: number;
  averageBillValue: number;
  suppliers: SupplierPurchaseSummary[];
}

export interface AgingInvoice {
  documentId: string;
  documentNumber: string;
  documentDate: string;
  dueDate: string;
  totalAmount: number;
  paidAmount: number;
  outstandingAmount: number;
  daysPastDue: number;
  agingBucket: string;
}

export interface PartyAging {
  partyId: string;
  partyCode: string;
  partyName: string;
  phone?: string;
  totalOutstanding: number;
  current: number;
  days1To30: number;
  days31To60: number;
  days61To90: number;
  days90Plus: number;
  invoices: AgingInvoice[];
}

export interface AgingSummary {
  totalOutstanding: number;
  current: number;
  days1To30: number;
  days31To60: number;
  days61To90: number;
  days90Plus: number;
  breakdown: PartyAging[];
}

export interface ConsolidatedAgingReport {
  receivables: AgingSummary;
  payables: AgingSummary;
  asOfDate: string;
}

export interface HsnTaxReportItem {
  hsnCode: string;
  description: string;
  quantity: number;
  unitCode: string;
  totalTaxableValue: number;
  cgstRate: number;
  cgstAmount: number;
  sgstRate: number;
  sgstAmount: number;
  igstRate: number;
  igstAmount: number;
  totalTaxAmount: number;
}

export interface StatutoryTaxReport {
  fromDate: string;
  toDate: string;
  totalTaxableOutward: number;
  totalOutputCgst: number;
  totalOutputSgst: number;
  totalOutputIgst: number;
  totalOutputTax: number;
  totalTaxableInward: number;
  totalInputCgst: number;
  totalInputSgst: number;
  totalInputIgst: number;
  totalInputTax: number;
  netCgstPayable: number;
  netSgstPayable: number;
  netIgstPayable: number;
  netTotalTaxPayable: number;
  outwardHsnBreakdown: HsnTaxReportItem[];
  inwardHsnBreakdown: HsnTaxReportItem[];
}
