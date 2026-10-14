# BusinessManagement ERP Platform - User & Administrator Manual

## 1. Introduction
Welcome to the **BusinessManagement ERP Platform**, a multi-tenant, enterprise-grade cloud business operating system tailored for trading, wholesale, distribution, and manufacturing enterprises.

---

## 2. Getting Started & Tenant Onboarding

### 2.1 Self-Service Registration
To establish a new enterprise tenant account:
1. Navigate to the login page and click **"Register Organization"**.
2. Complete the onboarding form:
   - **Organization Name**: Your legal business entity name.
   - **Organization Code**: Short unique identifier (e.g., `ACME-CORP`).
   - **Business Type**: Select **Trading / Wholesale** or **Manufacturing**.
   - **Base Currency**: Default billing currency (`INR`, `USD`, `EUR`, etc.).
   - **Branch Details**: Primary headquarters branch name, state code (e.g. `29` for Karnataka, `27` for Maharashtra), and GSTIN.
   - **Primary Warehouse**: Initial inventory depot name and code (`WH-MAIN`).
   - **Administrator Account**: Admin email and secure password.
3. Click **"Complete Onboarding"**. Your multi-tenant sandbox and relational schemas are provisioned immediately.

---

## 3. User & Role Administration (RBAC)

### 3.1 Role Configuration
1. Navigate to **Administration > Roles**.
2. Click **"Create Role"** (e.g., `Warehouse Manager`, `Sales Executive`, `Accountant`).
3. Select granular permissions across modules:
   - `STOCK_VIEW`, `STOCK_TRANSFER`, `STOCK_ADJUST` for inventory personnel.
   - `SALESORDER_CREATE`, `INVOICE_CREATE` for sales executives.
   - `PAYMENT_RECEIVE`, `LEDGER_VIEW`, `REPORT_FINANCIAL` for finance teams.
4. Click **"Save Role"**.

### 3.2 User Provisioning
1. Navigate to **Administration > Users**.
2. Click **"New User"**.
3. Provide full name, email, and assign one or more organizational roles.
4. Users receive an activation link to set their initial password.

---

## 4. Master Data Setup

### 4.1 Units of Measure & Categories
- **Units**: Set up base units (`KG`, `PCS`, `MTR`, `BOX`) under **Master Data > Units**.
- **Categories**: Create hierarchical product categories under **Master Data > Categories**.

### 4.2 Products & Catalog
1. Navigate to **Master Data > Products**.
2. Click **"Add Product"**:
   - **SKU / Code**: Unique item code (e.g. `PLAS-HDPE-01`).
   - **Name**: Detailed product title.
   - **HSN/SAC Code**: Statutory 6-to-8 digit classification code for GST compliance.
   - **GST Rate**: Applicable rate (`0%`, `5%`, `12%`, `18%`, `28%`).
   - **Purchase Price & Standard Selling Price**.
   - **Reorder Level & Safety Stock Threshold**.

### 4.3 Parties (Customers & Suppliers)
1. Navigate to **Master Data > Parties**.
2. Click **"Add Party"**:
   - Choose **Customer**, **Supplier**, or **Both**.
   - Enter legal name, billing address, state code, and 15-digit GSTIN.
   - Define **Credit Limit** and **Payment Terms (days)**.

---

## 5. Core Business Workflows

### 5.1 Procure-to-Pay (P2P) Cycle
1. **Purchase Order (PO)**: Navigate to **Procurement > Purchase Orders** -> Click **"New PO"** -> Select supplier, delivery warehouse, and items -> Submit for approval.
2. **Goods Receipt Note (GRN)**: When items arrive, open the approved PO and click **"Receive Goods (GRN)"**. Specify accepted quantities and storage location. Inventory stock is automatically updated.
3. **Purchase Bill**: Navigate to **Procurement > Bills** -> Match against received GRN -> Verify vendor invoice amount and GST tax -> Click **"Post Bill"**. A double-entry accounting journal is generated automatically.
4. **Supplier Payment**: Navigate to **Payments > Supplier Payments** -> Select supplier, payment account (Bank/Cash), enter amount, allocate against open bills, and click **"Submit Payment"**.

### 5.2 Order-to-Cash (O2C) Cycle
1. **Sales Order (SO)**: Navigate to **Sales > Orders** -> Select customer, branch, dispatch warehouse, line items, and discounts -> Click **"Confirm Order"**.
2. **Delivery Note**: Navigate to **Sales > Deliveries** -> Dispatch items -> Real-time inventory is relieved from warehouse stock via FIFO movement records.
3. **Sales Tax Invoice**: From the confirmed order or delivery, click **"Generate Invoice"**. System automatically applies intra-state (CGST + SGST) or inter-state (IGST) tax formulas based on customer State Code vs Branch State Code.
4. **Customer Receipt**: Navigate to **Payments > Customer Receipts** -> Record customer payment instrument (NEFT, UPI, Cheque, Cash) -> Allocate to open invoices -> Post to general ledger.

---

## 6. Multi-Warehouse Inventory Management

- **Stock Catalog**: Real-time on-hand, allocated, and available balances across all depots.
- **Stock Movements / Ledger**: Complete chronological audit trail of all transactions affecting inventory (GRN receipts, dispatches, adjustments, transfers).
- **Warehouse Transfers**: Dispatch stock from Source Warehouse -> Track in-transit status -> Confirm receipt at Destination Warehouse.
- **Stock Adjustments**: Record physical audit discrepancies (damage, shrinkage, cycle count reconciliation) with mandatory reason codes.

---

## 7. Financial Accounting & Double-Entry Ledger

- **Chart of Accounts**: Standard hierarchical structure covering Assets, Liabilities, Equity, Revenue, and Expenses.
- **General Ledger**: Filter and inspect transactional debits and credits for any account.
- **Trial Balance & Balance Sheet**: Real-time financial position statements balancing total debits with total credits.
- **GST Tax Audit Reports**: GSTR-1 (Outward supplies) and GSTR-3B summary reports for statutory tax filing.

---

## 8. Mobile App (.NET MAUI) Field Operations

The **BusinessManagement Mobile App** empowers warehouse personnel, route salesmen, and field agents:
- **Biometric / Quick Login**: Secure authentication with offline credential caching.
- **Stock Lookup**: Scan barcode or search SKU for instantaneous across-branch inventory availability.
- **Quick Sale**: Point-of-sale rapid billing with automated GST calculation and digital invoice sharing.
- **Expense Logging**: Record field expenses (fuel, food, travel) with immediate receipt attachment upload.
