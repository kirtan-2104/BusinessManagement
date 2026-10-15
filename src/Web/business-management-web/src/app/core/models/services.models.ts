export enum ProjectType {
  TimeAndMaterials = 1,
  FixedPrice = 2,
  Retainer = 3
}

export enum ProjectStatus {
  Planning = 1,
  Active = 2,
  OnHold = 3,
  Completed = 4,
  Cancelled = 5
}

export enum MilestoneStatus {
  Pending = 1,
  InProgress = 2,
  Completed = 3,
  Billed = 4
}

export enum TimesheetStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  Rejected = 4,
  Billed = 5
}

export enum BillingCycle {
  Monthly = 1,
  Quarterly = 2,
  Annual = 3
}

export enum ExpenseClaimStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  Rejected = 4,
  Billed = 5
}

export interface ProjectMilestone {
  id: string;
  projectId: string;
  title: string;
  description?: string;
  milestoneAmount: number;
  dueDate: string;
  completedDate?: string;
  status: MilestoneStatus;
  salesInvoiceId?: string;
}

export interface Project {
  id: string;
  projectCode: string;
  name: string;
  description?: string;
  clientId: string;
  clientName: string;
  type: ProjectType;
  status: ProjectStatus;
  startDate: string;
  endDate?: string;
  budgetHours: number;
  budgetAmount: number;
  defaultHourlyRate: number;
  defaultCostRate: number;
  totalLoggedHours: number;
  totalBillableHours: number;
  totalCost: number;
  totalRevenue: number;
  profitMarginPercent: number;
  milestones: ProjectMilestone[];
}

export interface CreateProjectRequest {
  projectCode: string;
  name: string;
  clientId: string;
  clientName: string;
  type: ProjectType;
  startDate: string;
  endDate?: string;
  budgetHours?: number;
  budgetAmount?: number;
  defaultHourlyRate?: number;
  defaultCostRate?: number;
  description?: string;
}

export interface CreateMilestoneRequest {
  title: string;
  milestoneAmount: number;
  dueDate: string;
  description?: string;
}

export interface ProjectProfitability {
  projectId: string;
  projectCode: string;
  name: string;
  clientName: string;
  type: ProjectType;
  status: ProjectStatus;
  budgetHours: number;
  actualHours: number;
  billableHours: number;
  budgetAmount: number;
  laborCost: number;
  expenseCost: number;
  totalCost: number;
  laborRevenue: number;
  milestoneRevenue: number;
  expenseRevenue: number;
  totalRevenue: number;
  netProfit: number;
  marginPercent: number;
}

export interface TimesheetEntry {
  id: string;
  projectId: string;
  projectCode: string;
  projectName: string;
  projectMilestoneId?: string;
  milestoneTitle?: string;
  userId: string;
  userName: string;
  workDate: string;
  hours: number;
  isBillable: boolean;
  hourlyBillingRate: number;
  hourlyCostRate: number;
  totalBillingAmount: number;
  totalCostAmount: number;
  description: string;
  status: TimesheetStatus;
  approvedByUserId?: string;
  approvedAt?: string;
  rejectionReason?: string;
  salesInvoiceId?: string;
}

export interface LogTimesheetRequest {
  projectId: string;
  workDate: string;
  hours: number;
  isBillable: boolean;
  description: string;
  milestoneId?: string;
  overrideHourlyBillingRate?: number;
  overrideHourlyCostRate?: number;
}

export interface ServiceContract {
  id: string;
  contractNumber: string;
  clientId: string;
  clientName: string;
  projectId?: string;
  title: string;
  startDate: string;
  endDate: string;
  retainerAmount: number;
  billingCycle: BillingCycle;
  isActive: boolean;
  termsAndConditions?: string;
}

export interface CreateServiceContractRequest {
  contractNumber: string;
  clientId: string;
  clientName: string;
  title: string;
  startDate: string;
  endDate: string;
  retainerAmount: number;
  billingCycle?: BillingCycle;
  projectId?: string;
  termsAndConditions?: string;
}

export interface ProjectExpenseClaim {
  id: string;
  projectId: string;
  projectCode: string;
  projectName: string;
  userId: string;
  userName: string;
  expenseDate: string;
  category: string;
  amount: number;
  currency: string;
  isClientBillable: boolean;
  markupPercent: number;
  billedAmount: number;
  description: string;
  receiptAttachmentUrl?: string;
  status: ExpenseClaimStatus;
  approvedByUserId?: string;
  approvedAt?: string;
  rejectionReason?: string;
  salesInvoiceId?: string;
}

export interface CreateExpenseClaimRequest {
  projectId: string;
  expenseDate: string;
  category: string;
  amount: number;
  currency: string;
  isClientBillable: boolean;
  markupPercent: number;
  description: string;
  receiptAttachmentUrl?: string;
}

export interface GenerateServiceInvoiceRequest {
  timesheetIds?: string[];
  milestoneIds?: string[];
  expenseClaimIds?: string[];
  invoiceNotes?: string;
}

export interface ServiceInvoiceResult {
  projectId: string;
  projectCode: string;
  clientName: string;
  billedTimesheetsCount: number;
  billedMilestonesCount: number;
  billedExpensesCount: number;
  totalLaborAmount: number;
  totalMilestoneAmount: number;
  totalExpenseAmount: number;
  totalInvoiceAmount: number;
  invoiceReferenceCode: string;
}
