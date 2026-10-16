import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { permissionGuard } from './core/guards/permission.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent)
  },
  {
    path: 'dashboard',
    canActivate: [authGuard],
    loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent)
  },
  {
    path: 'admin/users',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'USER_VIEW' },
    loadComponent: () => import('./features/admin/users.component').then(m => m.UsersComponent)
  },
  {
    path: 'admin/roles',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'ROLE_MANAGE' },
    loadComponent: () => import('./features/admin/roles.component').then(m => m.RolesComponent)
  },
  {
    path: 'admin/subscription',
    canActivate: [authGuard],
    loadComponent: () => import('./features/admin/tenant-billing.component').then(m => m.TenantBillingComponent)
  },
  {
    path: 'admin/platform',
    canActivate: [authGuard],
    loadComponent: () => import('./features/admin/platform-admin.component').then(m => m.PlatformAdminComponent)
  },
  {
    path: 'customization',
    canActivate: [authGuard],
    loadComponent: () => import('./features/customization/customization.component').then(m => m.CustomizationComponent)
  },
  {
    path: 'workflow/approvals',
    canActivate: [authGuard],
    loadComponent: () => import('./features/customization/customization.component').then(m => m.CustomizationComponent)
  },
  {
    path: 'products',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PRODUCT_VIEW' },
    loadComponent: () => import('./features/master-data/products.component').then(m => m.ProductsComponent)
  },
  {
    path: 'parties',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PARTY_VIEW' },
    loadComponent: () => import('./features/master-data/parties.component').then(m => m.PartiesComponent)
  },
  {
    path: 'categories',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PRODUCT_VIEW' },
    loadComponent: () => import('./features/master-data/categories.component').then(m => m.CategoriesComponent)
  },
  {
    path: 'units',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PRODUCT_VIEW' },
    loadComponent: () => import('./features/master-data/units.component').then(m => m.UnitsComponent)
  },
  {
    path: 'locations',
    canActivate: [authGuard],
    loadComponent: () => import('./features/master-data/locations.component').then(m => m.LocationsComponent)
  },
  {
    path: 'procurement/orders',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PURCHASE_VIEW' },
    loadComponent: () => import('./features/procurement/orders.component').then(m => m.PurchaseOrdersComponent)
  },
  {
    path: 'procurement/receipts',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PURCHASE_VIEW' },
    loadComponent: () => import('./features/procurement/receipts.component').then(m => m.GoodsReceiptsComponent)
  },
  {
    path: 'procurement/bills',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PURCHASE_VIEW' },
    loadComponent: () => import('./features/procurement/bills.component').then(m => m.PurchaseBillsComponent)
  },
  {
    path: 'procurement/bills/new',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PURCHASE_CREATE' },
    loadComponent: () => import('./features/procurement/create-purchase-bill.component').then(m => m.CreatePurchaseBillComponent)
  },
  {
    path: 'procurement/payments',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PAYMENT_VIEW' },
    loadComponent: () => import('./features/payments/supplier-payments.component').then(m => m.SupplierPaymentsComponent)
  },
  {
    path: 'payments/supplier-payments',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PAYMENT_VIEW' },
    loadComponent: () => import('./features/payments/supplier-payments.component').then(m => m.SupplierPaymentsComponent)
  },
  {
    path: 'payments/receivables',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'RECEIVABLE_VIEW' },
    loadComponent: () => import('./features/payments/receivables.component').then(m => m.ReceivablesComponent)
  },
  {
    path: 'payments/payables',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PAYABLE_VIEW' },
    loadComponent: () => import('./features/payments/payables.component').then(m => m.PayablesComponent)
  },
  {
    path: 'payments/expenses',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'EXPENSE_VIEW' },
    loadComponent: () => import('./features/payments/expenses.component').then(m => m.ExpensesComponent)
  },
  {
    path: 'finance/accounts',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'ACCOUNT_VIEW' },
    loadComponent: () => import('./features/finance/chart-of-accounts.component').then(m => m.ChartOfAccountsComponent)
  },
  {
    path: 'finance/journals',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'JOURNAL_VIEW' },
    loadComponent: () => import('./features/finance/journal-entries.component').then(m => m.JournalEntriesComponent)
  },
  {
    path: 'finance/periods',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PERIOD_VIEW' },
    loadComponent: () => import('./features/finance/financial-periods.component').then(m => m.FinancialPeriodsComponent)
  },
  {
    path: 'finance/ledger',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'LEDGER_VIEW' },
    loadComponent: () => import('./features/finance/general-ledger.component').then(m => m.GeneralLedgerComponent)
  },
  {
    path: 'inventory/stock',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'STOCK_VIEW' },
    loadComponent: () => import('./features/inventory/stock-catalog.component').then(m => m.StockCatalogComponent)
  },
  {
    path: 'inventory/ledger',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'STOCK_VIEW' },
    loadComponent: () => import('./features/inventory/stock-ledger.component').then(m => m.StockLedgerComponent)
  },
  {
    path: 'inventory/transfers',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'STOCK_VIEW' },
    loadComponent: () => import('./features/inventory/warehouse-transfers.component').then(m => m.WarehouseTransfersComponent)
  },
  {
    path: 'inventory/adjustments',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'STOCK_VIEW' },
    loadComponent: () => import('./features/inventory/stock-adjustments.component').then(m => m.StockAdjustmentsComponent)
  },
  {
    path: 'inventory/reconciliation',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'STOCK_VIEW' },
    loadComponent: () => import('./features/inventory/reconciliation.component').then(m => m.ReconciliationComponent)
  },
  {
    path: 'sales/orders',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'SALES_VIEW' },
    loadComponent: () => import('./features/sales/orders.component').then(m => m.SalesOrdersComponent)
  },
  {
    path: 'sales/deliveries',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'SALES_VIEW' },
    loadComponent: () => import('./features/sales/deliveries.component').then(m => m.DeliveriesComponent)
  },
  {
    path: 'sales/invoices',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'SALES_VIEW' },
    loadComponent: () => import('./features/sales/invoices.component').then(m => m.InvoicesComponent)
  },
  {
    path: 'sales/invoices/new',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'SALES_CREATE' },
    loadComponent: () => import('./features/sales/create-sales-invoice.component').then(m => m.CreateSalesInvoiceComponent)
  },
  {
    path: 'sales/receipts',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PAYMENT_VIEW' },
    loadComponent: () => import('./features/sales/receipts.component').then(m => m.ReceiptsComponent)
  },
  {
    path: 'sales/receipts/new',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PAYMENT_CREATE' },
    loadComponent: () => import('./features/sales/create-customer-receipt.component').then(m => m.CreateCustomerReceiptComponent)
  },
  {
    path: 'payments/receipts/new',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'PAYMENT_CREATE' },
    loadComponent: () => import('./features/sales/create-customer-receipt.component').then(m => m.CreateCustomerReceiptComponent)
  },
  {
    path: 'sales/returns',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'SALES_VIEW' },
    loadComponent: () => import('./features/sales/returns.component').then(m => m.ReturnsComponent)
  },
  {
    path: 'tax/configuration',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'TAX_VIEW' },
    loadComponent: () => import('./features/tax/tax-configuration.component').then(m => m.TaxConfigurationComponent)
  },
  {
    path: 'tax/rates',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'TAX_VIEW' },
    loadComponent: () => import('./features/tax/tax-rates.component').then(m => m.TaxRatesComponent)
  },
  {
    path: 'tax/hsn-sac',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'TAX_VIEW' },
    loadComponent: () => import('./features/tax/hsn-sac-catalog.component').then(m => m.HsnSacCatalogComponent)
  },
  {
    path: 'tax/simulator',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'TAX_VIEW' },
    loadComponent: () => import('./features/tax/tax-simulator.component').then(m => m.TaxSimulatorComponent)
  },
  {
    path: 'reports',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'REPORT_VIEW' },
    loadComponent: () => import('./features/reports/reports-portal.component').then(m => m.ReportsPortalComponent)
  },
  {
    path: 'ai-assistant',
    canActivate: [authGuard],
    loadComponent: () => import('./features/ai-assistant/ai-assistant.component').then(m => m.AiAssistantComponent)
  },
  {
    path: 'pos',
    canActivate: [authGuard],
    loadComponent: () => import('./features/pos/pos-terminal.component').then(m => m.PosTerminalComponent)
  },
  {
    path: 'manufacturing/boms',
    canActivate: [authGuard],
    loadComponent: () => import('./features/manufacturing/bom-management.component').then(m => m.BomManagementComponent)
  },
  {
    path: 'manufacturing/orders',
    canActivate: [authGuard],
    loadComponent: () => import('./features/manufacturing/production-orders.component').then(m => m.ProductionOrdersComponent)
  },
  {
    path: 'services/projects',
    canActivate: [authGuard],
    loadComponent: () => import('./features/services/project-portfolio.component').then(m => m.ProjectPortfolioComponent)
  },
  {
    path: 'services/timesheets',
    canActivate: [authGuard],
    loadComponent: () => import('./features/services/timesheet-management.component').then(m => m.TimesheetManagementComponent)
  },
  {
    path: 'restaurant/floor-plan',
    canActivate: [authGuard],
    loadComponent: () => import('./features/restaurant/floor-plan-pos.component').then(m => m.FloorPlanPosComponent)
  },
  {
    path: 'restaurant/kds',
    canActivate: [authGuard],
    loadComponent: () => import('./features/restaurant/kitchen-display.component').then(m => m.KitchenDisplayComponent)
  },
  {
    path: 'realestate/properties',
    canActivate: [authGuard],
    loadComponent: () => import('./features/realestate/property-portfolio.component').then(m => m.PropertyPortfolioComponent)
  },
  {
    path: 'realestate/leases',
    canActivate: [authGuard],
    loadComponent: () => import('./features/realestate/lease-management.component').then(m => m.LeaseManagementComponent)
  },
  {
    path: 'logistics/fleet',
    canActivate: [authGuard],
    loadComponent: () => import('./features/logistics/fleet-management.component').then(m => m.FleetManagementComponent)
  },
  {
    path: 'logistics/trips',
    canActivate: [authGuard],
    loadComponent: () => import('./features/logistics/trip-dispatch.component').then(m => m.TripDispatchComponent)
  },
  {
    path: 'agriculture/procurement',
    canActivate: [authGuard],
    loadComponent: () => import('./features/agriculture/commodity-procurement.component').then(m => m.CommodityProcurementComponent)
  },
  {
    path: 'agriculture/storage',
    canActivate: [authGuard],
    loadComponent: () => import('./features/agriculture/cold-storage.component').then(m => m.ColdStorageComponent)
  },
  {
    path: 'payroll',
    canActivate: [authGuard],
    loadComponent: () => import('./features/payroll/payroll-management.component').then(m => m.PayrollManagementComponent)
  },
  {
    path: 'assets',
    canActivate: [authGuard],
    loadComponent: () => import('./features/assetmanagement/asset-management.component').then(m => m.AssetManagementComponent)
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'dashboard'
  },
  {
    path: '**',
    redirectTo: 'dashboard'
  }
];
