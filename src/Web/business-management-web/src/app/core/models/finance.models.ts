export enum AccountClassification {
  Asset = 1,
  Liability = 2,
  Equity = 3,
  Revenue = 4,
  Expense = 5
}

export enum AccountCategory {
  BankAndCash = 1,
  AccountsReceivable = 2,
  Inventory = 3,
  CurrentAsset = 4,
  FixedAsset = 5,
  AccountsPayable = 6,
  CurrentLiability = 7,
  LongTermLiability = 8,
  EquityCapital = 9,
  RetainedEarnings = 10,
  OperatingRevenue = 11,
  OtherIncome = 12,
  CostOfGoodsSold = 13,
  OperatingExpense = 14,
  TaxExpense = 15
}

export enum FiscalPeriodStatus {
  Open = 1,
  Closed = 2,
  Locked = 3
}

export enum JournalEntryStatus {
  Draft = 0,
  Posted = 1,
  Reversed = 2
}

export enum JournalSourceType {
  Manual = 0,
  SalesInvoice = 1,
  PurchaseBill = 2,
  CustomerReceipt = 3,
  SupplierPayment = 4,
  Expense = 5,
  InventoryAdjustment = 6,
  OpeningBalance = 7
}

export interface Account {
  id: string;
  code: string;
  name: string;
  description?: string;
  classification: AccountClassification;
  category: AccountCategory;
  parentAccountId?: string;
  parentAccountCode?: string;
  parentAccountName?: string;
  currency: string;
  isActive: boolean;
  isSystemAccount: boolean;
  isReconciliationAccount: boolean;
  createdAt: string;
}

export interface AccountTreeNode {
  id: string;
  code: string;
  name: string;
  description?: string;
  classification: AccountClassification;
  category: AccountCategory;
  currency: string;
  isActive: boolean;
  isSystemAccount: boolean;
  children: AccountTreeNode[];
}

export interface CreateAccountRequest {
  code: string;
  name: string;
  description?: string;
  classification: AccountClassification;
  category: AccountCategory;
  parentAccountId?: string;
  currency?: string;
}

export interface UpdateAccountRequest {
  name: string;
  description?: string;
  category: AccountCategory;
  parentAccountId?: string;
}

export interface FiscalYear {
  id: string;
  name: string;
  startDate: string;
  endDate: string;
  isClosed: boolean;
  periods: FinancialPeriod[];
}

export interface FinancialPeriod {
  id: string;
  fiscalYearId: string;
  periodNumber: number;
  name: string;
  startDate: string;
  endDate: string;
  status: FiscalPeriodStatus;
  isOpen: boolean;
}

export interface CreateFiscalYearRequest {
  name: string;
  startDate: string;
  endDate: string;
}

export interface JournalEntryLine {
  id: string;
  accountId: string;
  accountCode: string;
  accountName: string;
  debit: number;
  credit: number;
  description?: string;
}

export interface JournalEntry {
  id: string;
  branchId: string;
  entryNumber: string;
  date: string;
  postingDate?: string;
  status: JournalEntryStatus;
  sourceType: JournalSourceType;
  sourceDocumentId?: string;
  sourceDocumentNumber?: string;
  narration: string;
  totalAmount: number;
  isReversed: boolean;
  reversedAt?: string;
  reversedBy?: string;
  reversalReason?: string;
  reversingJournalEntryId?: string;
  createdAt: string;
  lines: JournalEntryLine[];
}

export interface CreateJournalEntryLineRequest {
  accountId: string;
  debit: number;
  credit: number;
  description?: string;
}

export interface CreateJournalEntryRequest {
  branchId: string;
  date: string;
  narration: string;
  lines: CreateJournalEntryLineRequest[];
  sourceType?: JournalSourceType;
  sourceDocumentId?: string;
  sourceDocumentNumber?: string;
}

export interface ReverseJournalRequest {
  reason: string;
}

export interface LedgerTransactionLine {
  date: string;
  entryNumber: string;
  journalEntryId: string;
  sourceType: JournalSourceType;
  sourceDocumentNumber?: string;
  narration: string;
  debit: number;
  credit: number;
  runningBalance: number;
}

export interface AccountLedgerStatement {
  accountId: string;
  accountCode: string;
  accountName: string;
  classification: AccountClassification;
  category: AccountCategory;
  currency: string;
  fromDate: string;
  toDate: string;
  openingBalance: number;
  totalDebits: number;
  totalCredits: number;
  closingBalance: number;
  transactions: LedgerTransactionLine[];
}

export interface TrialBalanceItem {
  accountId: string;
  accountCode: string;
  accountName: string;
  classification: AccountClassification;
  category: AccountCategory;
  totalDebit: number;
  totalCredit: number;
  netDebit: number;
  netCredit: number;
}

export interface TrialBalanceReport {
  asOfDate: string;
  totalDebit: number;
  totalCredit: number;
  isBalanced: boolean;
  difference: number;
  accounts: TrialBalanceItem[];
}
