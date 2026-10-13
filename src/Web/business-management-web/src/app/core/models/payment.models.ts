export enum PaymentMethod {
  Cash = 1,
  BankTransfer = 2,
  Cheque = 3,
  UPI = 4,
  Card = 5
}

export enum ExpenseStatus {
  Draft = 1,
  Approved = 2,
  Paid = 3,
  Cancelled = 4
}

// Supplier Payment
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
  allocations?: PaymentAllocationInput[];
}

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
  allocations: PaymentAllocation[];
}

export interface ReversePaymentRequest {
  reason: string;
}

// Receivables
export interface ReceivablesSummary {
  totalReceivables: number;
  totalOverdue: number;
  overdueCustomersCount: number;
  totalCustomersWithBalance: number;
}

export interface CustomerAgingItem {
  customerId: string;
  customerName: string;
  customerCode?: string;
  totalOutstanding: number;
  currentDue: number;
  overdue1To30: number;
  overdue31To60: number;
  overdue61To90: number;
  overdueOver90: number;
  openInvoicesCount: number;
  earliestDueDate?: string;
}

export interface StatementTransaction {
  date: string;
  documentType: string;
  documentNumber: string;
  referenceNumber?: string;
  debitAmount: number;
  creditAmount: number;
  runningBalance: number;
  notes?: string;
}

export interface CustomerStatement {
  customerId: string;
  customerName: string;
  customerCode?: string;
  fromDate: string;
  toDate: string;
  openingBalance: number;
  totalDebits: number;
  totalCredits: number;
  closingBalance: number;
  transactions: StatementTransaction[];
}

// Payables
export interface PayablesSummary {
  totalPayables: number;
  totalOverdue: number;
  overdueSuppliersCount: number;
  totalSuppliersWithBalance: number;
}

export interface SupplierAgingItem {
  supplierId: string;
  supplierName: string;
  supplierCode?: string;
  totalOutstanding: number;
  currentDue: number;
  overdue1To30: number;
  overdue31To60: number;
  overdue61To90: number;
  overdueOver90: number;
  openBillsCount: number;
  earliestDueDate?: string;
}

export interface SupplierStatement {
  supplierId: string;
  supplierName: string;
  supplierCode?: string;
  fromDate: string;
  toDate: string;
  openingBalance: number;
  totalDebits: number;
  totalCredits: number;
  closingBalance: number;
  transactions: StatementTransaction[];
}

// Expenses
export interface ExpenseCategory {
  id: string;
  name: string;
  code: string;
  description?: string;
  isActive: boolean;
  createdAt: string;
}

export interface CreateExpenseCategoryRequest {
  name: string;
  code: string;
  description?: string;
}

export interface CreateExpenseRequest {
  branchId: string;
  expenseCategoryId: string;
  expenseDate: string;
  amount: number;
  taxAmount?: number;
  paymentMethod: PaymentMethod;
  currency?: string;
  paidTo?: string;
  referenceNumber?: string;
  description?: string;
  receiptAttachmentUrl?: string;
}

export interface ExpenseEntry {
  id: string;
  branchId: string;
  branchName?: string;
  expenseCategoryId: string;
  expenseCategoryName: string;
  expenseCategoryCode: string;
  expenseNumber: string;
  expenseDate: string;
  amount: number;
  taxAmount: number;
  totalAmount: number;
  currency: string;
  paymentMethod: PaymentMethod;
  paymentMethodName: string;
  paidTo?: string;
  referenceNumber?: string;
  description?: string;
  receiptAttachmentUrl?: string;
  status: ExpenseStatus;
  statusName: string;
  approvedBy?: string;
  approvedAt?: string;
  cancellationReason?: string;
  cancelledBy?: string;
  cancelledAt?: string;
  createdAt: string;
  createdBy: string;
}

export interface ExpenseFilter {
  branchId?: string;
  categoryId?: string;
  status?: ExpenseStatus;
  fromDate?: string;
  toDate?: string;
  page?: number;
  pageSize?: number;
}

export interface ExpenseCategoryBreakdown {
  expenseCategoryId: string;
  expenseCategoryName: string;
  expenseCategoryCode: string;
  totalAmount: number;
  voucherCount: number;
  percentage: number;
}

export interface ExpenseAnalytics {
  totalExpense: number;
  totalTax: number;
  voucherCount: number;
  fromDate: string;
  toDate: string;
  categories: ExpenseCategoryBreakdown[];
}
