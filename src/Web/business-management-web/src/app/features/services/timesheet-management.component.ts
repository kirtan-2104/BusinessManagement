import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ServicesService } from '../../core/services/services.service';
import { ToastService } from '../../core/services/toast.service';
import {
  Project,
  TimesheetEntry,
  TimesheetStatus,
  ProjectExpenseClaim,
  ExpenseClaimStatus,
  LogTimesheetRequest,
  CreateExpenseClaimRequest,
  GenerateServiceInvoiceRequest,
  ServiceInvoiceResult,
  ProjectMilestone,
  MilestoneStatus
} from '../../core/models/services.models';

@Component({
  selector: 'app-timesheet-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="timesheet-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">⏱️</span>
            <div>
              <h1 class="page-title">Timesheets, Expenses & Invoicing</h1>
              <p class="page-subtitle">Track billable consultant hours, client-reimbursable expenses, and automated billing</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="refreshAll()">
            <span class="icon">🔄</span> Refresh
          </button>
          @if (activeTab() === 'timesheets') {
            <button class="btn btn-primary" (click)="openLogTimesheetModal()">
              <span class="icon">➕</span> Log Hours
            </button>
          } @else if (activeTab() === 'expenses') {
            <button class="btn btn-primary" (click)="openLogExpenseModal()">
              <span class="icon">➕</span> Submit Expense
            </button>
          } @else if (activeTab() === 'invoicing') {
            <button class="btn btn-success" (click)="openInvoiceModal()">
              <span class="icon">🧾</span> Generate Client Invoice
            </button>
          }
        </div>
      </header>

      <!-- NAVIGATION TABS -->
      <div class="tabs-nav">
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'timesheets'"
          (click)="setActiveTab('timesheets')"
        >
          ⏱️ Timesheets
          <span class="tab-badge">{{ timesheets().length }}</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'expenses'"
          (click)="setActiveTab('expenses')"
        >
          💸 Project Expenses
          <span class="tab-badge">{{ expenses().length }}</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'invoicing'"
          (click)="setActiveTab('invoicing')"
        >
          ⚡ Billing & Invoicing
        </button>
      </div>

      <!-- METRICS BANNER -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Total Logged Hours</span>
          <span class="stat-value">{{ getTotalHours() | number:'1.1-1' }} hrs</span>
          <span class="stat-desc">{{ getBillableHours() | number:'1.1-1' }} billable ({{ getBillableRatio() }}%)</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Pending Approval</span>
          <span class="stat-value">{{ getPendingApprovalCount() }}</span>
          <span class="stat-desc">Awaiting manager review</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Billable Labor Value</span>
          <span class="stat-value">\${{ getBillableLaborValue() | number:'1.2-2' }}</span>
          <span class="stat-desc">Client billable work</span>
        </div>
        <div class="stat-card stat-warning">
          <span class="stat-label">Billable Expenses</span>
          <span class="stat-value">\${{ getBillableExpensesTotal() | number:'1.2-2' }}</span>
          <span class="stat-desc">Markups included</span>
        </div>
      </div>

      <!-- TAB 1: TIMESHEETS -->
      @if (activeTab() === 'timesheets') {
        <div class="tab-content">
          <!-- FILTER BAR -->
          <div class="filter-bar">
            <div class="filter-group">
              <label>Project:</label>
              <select [(ngModel)]="filterProjectId" (change)="loadTimesheets()">
                <option value="">All Projects</option>
                @for (p of projects(); track p.id) {
                  <option [value]="p.id">[{{ p.projectCode }}] {{ p.name }}</option>
                }
              </select>
            </div>

            <div class="filter-group">
              <label>Status:</label>
              <select [(ngModel)]="filterTimesheetStatus" (change)="loadTimesheets()">
                <option [ngValue]="null">All Statuses</option>
                <option [ngValue]="TimesheetStatus.Draft">Draft</option>
                <option [ngValue]="TimesheetStatus.Submitted">Submitted</option>
                <option [ngValue]="TimesheetStatus.Approved">Approved</option>
                <option [ngValue]="TimesheetStatus.Rejected">Rejected</option>
                <option [ngValue]="TimesheetStatus.Billed">Billed</option>
              </select>
            </div>
          </div>

          <!-- TIMESHEET TABLE -->
          <div class="card table-card">
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Date</th>
                    <th>Project</th>
                    <th>Consultant</th>
                    <th>Hours</th>
                    <th>Billable</th>
                    <th>Rate</th>
                    <th>Total</th>
                    <th>Description</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (entry of timesheets(); track entry.id) {
                    <tr>
                      <td class="font-medium">{{ entry.workDate | date:'mediumDate' }}</td>
                      <td>
                        <div class="project-cell">
                          <span class="code-badge">{{ entry.projectCode }}</span>
                          <span class="proj-name">{{ entry.projectName }}</span>
                        </div>
                      </td>
                      <td>{{ entry.userName }}</td>
                      <td>
                        <span class="hours-badge">{{ entry.hours }}h</span>
                      </td>
                      <td>
                        @if (entry.isBillable) {
                          <span class="badge badge-success">Yes</span>
                        } @else {
                          <span class="badge badge-secondary">Non-billable</span>
                        }
                      </td>
                      <td>\${{ entry.hourlyBillingRate | number:'1.2-2' }}/h</td>
                      <td class="font-bold">\${{ entry.totalBillingAmount | number:'1.2-2' }}</td>
                      <td class="desc-cell" [title]="entry.description">{{ entry.description }}</td>
                      <td>
                        <span class="status-badge" [ngClass]="getTimesheetStatusClass(entry.status)">
                          {{ getTimesheetStatusText(entry.status) }}
                        </span>
                        @if (entry.rejectionReason) {
                          <div class="rejection-note" [title]="entry.rejectionReason">⚠️ {{ entry.rejectionReason }}</div>
                        }
                      </td>
                      <td class="actions-cell">
                        @if (entry.status === TimesheetStatus.Draft) {
                          <button class="btn-action btn-submit" (click)="submitTimesheet(entry.id)" title="Submit for Approval">
                            🚀 Submit
                          </button>
                        } @else if (entry.status === TimesheetStatus.Submitted) {
                          <button class="btn-action btn-approve" (click)="approveTimesheet(entry.id)" title="Approve">
                            ✅
                          </button>
                          <button class="btn-action btn-reject" (click)="openRejectDialog('timesheet', entry.id)" title="Reject">
                            ❌
                          </button>
                        } @else if (entry.status === TimesheetStatus.Approved) {
                          <span class="text-muted small">Ready to Bill</span>
                        } @else if (entry.status === TimesheetStatus.Billed) {
                          <span class="text-success small">Invoiced</span>
                        }
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="10" class="empty-state">
                        <span class="empty-icon">⏱️</span>
                        <p>No timesheets found matching your filters.</p>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </div>
        </div>
      }

      <!-- TAB 2: EXPENSES -->
      @if (activeTab() === 'expenses') {
        <div class="tab-content">
          <!-- FILTER BAR -->
          <div class="filter-bar">
            <div class="filter-group">
              <label>Project:</label>
              <select [(ngModel)]="filterExpenseProjectId" (change)="loadExpenses()">
                <option value="">All Projects</option>
                @for (p of projects(); track p.id) {
                  <option [value]="p.id">[{{ p.projectCode }}] {{ p.name }}</option>
                }
              </select>
            </div>

            <div class="filter-group">
              <label>Status:</label>
              <select [(ngModel)]="filterExpenseStatus" (change)="loadExpenses()">
                <option [ngValue]="null">All Statuses</option>
                <option [ngValue]="ExpenseClaimStatus.Draft">Draft</option>
                <option [ngValue]="ExpenseClaimStatus.Submitted">Submitted</option>
                <option [ngValue]="ExpenseClaimStatus.Approved">Approved</option>
                <option [ngValue]="ExpenseClaimStatus.Rejected">Rejected</option>
                <option [ngValue]="ExpenseClaimStatus.Billed">Billed</option>
              </select>
            </div>
          </div>

          <!-- EXPENSES TABLE -->
          <div class="card table-card">
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Date</th>
                    <th>Project</th>
                    <th>Claimant</th>
                    <th>Category</th>
                    <th>Incurred Cost</th>
                    <th>Client Billable</th>
                    <th>Markup</th>
                    <th>Billed to Client</th>
                    <th>Description</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (claim of expenses(); track claim.id) {
                    <tr>
                      <td class="font-medium">{{ claim.expenseDate | date:'mediumDate' }}</td>
                      <td>
                        <div class="project-cell">
                          <span class="code-badge">{{ claim.projectCode }}</span>
                          <span class="proj-name">{{ claim.projectName }}</span>
                        </div>
                      </td>
                      <td>{{ claim.userName }}</td>
                      <td>
                        <span class="category-badge">{{ claim.category }}</span>
                      </td>
                      <td class="font-medium">\${{ claim.amount | number:'1.2-2' }} {{ claim.currency }}</td>
                      <td>
                        @if (claim.isClientBillable) {
                          <span class="badge badge-success">Yes</span>
                        } @else {
                          <span class="badge badge-secondary">No (Internal)</span>
                        }
                      </td>
                      <td>+{{ claim.markupPercent }}%</td>
                      <td class="font-bold text-success">
                        @if (claim.isClientBillable) {
                          \${{ claim.billedAmount | number:'1.2-2' }}
                        } @else {
                          $0.00
                        }
                      </td>
                      <td class="desc-cell" [title]="claim.description">{{ claim.description }}</td>
                      <td>
                        <span class="status-badge" [ngClass]="getExpenseStatusClass(claim.status)">
                          {{ getExpenseStatusText(claim.status) }}
                        </span>
                        @if (claim.rejectionReason) {
                          <div class="rejection-note" [title]="claim.rejectionReason">⚠️ {{ claim.rejectionReason }}</div>
                        }
                      </td>
                      <td class="actions-cell">
                        @if (claim.status === ExpenseClaimStatus.Draft) {
                          <button class="btn-action btn-submit" (click)="submitExpense(claim.id)" title="Submit Claim">
                            🚀 Submit
                          </button>
                        } @else if (claim.status === ExpenseClaimStatus.Submitted) {
                          <button class="btn-action btn-approve" (click)="approveExpense(claim.id)" title="Approve">
                            ✅
                          </button>
                          <button class="btn-action btn-reject" (click)="openRejectDialog('expense', claim.id)" title="Reject">
                            ❌
                          </button>
                        } @else if (claim.status === ExpenseClaimStatus.Approved) {
                          <span class="text-muted small">Ready to Bill</span>
                        } @else if (claim.status === ExpenseClaimStatus.Billed) {
                          <span class="text-success small">Invoiced</span>
                        }
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="11" class="empty-state">
                        <span class="empty-icon">💸</span>
                        <p>No expense claims found matching your filters.</p>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </div>
        </div>
      }

      <!-- TAB 3: INVOICING & BILLING -->
      @if (activeTab() === 'invoicing') {
        <div class="tab-content">
          <div class="invoicing-panel card">
            <div class="panel-header">
              <h3>⚡ Automated Service Billing Wizard</h3>
              <p>Consolidate approved timesheets, completed deliverables, and reimbursable client expenses into an official sales invoice.</p>
            </div>

            <div class="project-selector-row">
              <label>Select Project to Invoice:</label>
              <select [(ngModel)]="invoicingProjectId" (change)="onInvoicingProjectChange()">
                <option value="">-- Choose Project --</option>
                @for (p of projects(); track p.id) {
                  <option [value]="p.id">[{{ p.projectCode }}] {{ p.name }} - {{ p.clientName }}</option>
                }
              </select>
            </div>

            @if (selectedInvoicingProject) {
              <div class="billing-sections-grid">
                <!-- APPROVED TIMESHEETS SECTION -->
                <div class="billing-sub-card">
                  <div class="sub-card-header">
                    <h4>⏱️ Approved Timesheets ({{ unbilledTimesheets.length }})</h4>
                    <button class="btn-link" (click)="toggleAllTimesheets()">
                      {{ isAllTimesheetsSelected() ? 'Deselect All' : 'Select All' }}
                    </button>
                  </div>
                  <div class="items-list">
                    @for (t of unbilledTimesheets; track t.id) {
                      <div class="billing-item-row" [class.selected]="selectedTimesheetIds.has(t.id)">
                        <input
                          type="checkbox"
                          [checked]="selectedTimesheetIds.has(t.id)"
                          (change)="toggleTimesheetSelection(t.id)"
                        />
                        <div class="item-info">
                          <span class="item-title">{{ t.workDate | date:'shortDate' }} - {{ t.userName }}</span>
                          <span class="item-subtitle">{{ t.hours }}h &#64; \${{ t.hourlyBillingRate }}/h ({{ t.description }})</span>
                        </div>
                        <span class="item-amount">\${{ t.totalBillingAmount | number:'1.2-2' }}</span>
                      </div>
                    } @empty {
                      <p class="empty-sub">No unbilled approved timesheets for this project.</p>
                    }
                  </div>
                </div>

                <!-- COMPLETED MILESTONES SECTION -->
                <div class="billing-sub-card">
                  <div class="sub-card-header">
                    <h4>🏁 Completed Milestones ({{ unbilledMilestones.length }})</h4>
                    <button class="btn-link" (click)="toggleAllMilestones()">
                      {{ isAllMilestonesSelected() ? 'Deselect All' : 'Select All' }}
                    </button>
                  </div>
                  <div class="items-list">
                    @for (m of unbilledMilestones; track m.id) {
                      <div class="billing-item-row" [class.selected]="selectedMilestoneIds.has(m.id)">
                        <input
                          type="checkbox"
                          [checked]="selectedMilestoneIds.has(m.id)"
                          (change)="toggleMilestoneSelection(m.id)"
                        />
                        <div class="item-info">
                          <span class="item-title">{{ m.title }}</span>
                          <span class="item-subtitle">Due {{ m.dueDate | date:'shortDate' }}</span>
                        </div>
                        <span class="item-amount">\${{ m.milestoneAmount | number:'1.2-2' }}</span>
                      </div>
                    } @empty {
                      <p class="empty-sub">No completed unbilled milestones for this project.</p>
                    }
                  </div>
                </div>

                <!-- APPROVED EXPENSES SECTION -->
                <div class="billing-sub-card">
                  <div class="sub-card-header">
                    <h4>💸 Approved Reimbursable Expenses ({{ unbilledExpenses.length }})</h4>
                    <button class="btn-link" (click)="toggleAllExpenses()">
                      {{ isAllExpensesSelected() ? 'Deselect All' : 'Select All' }}
                    </button>
                  </div>
                  <div class="items-list">
                    @for (e of unbilledExpenses; track e.id) {
                      <div class="billing-item-row" [class.selected]="selectedExpenseIds.has(e.id)">
                        <input
                          type="checkbox"
                          [checked]="selectedExpenseIds.has(e.id)"
                          (change)="toggleExpenseSelection(e.id)"
                        />
                        <div class="item-info">
                          <span class="item-title">[{{ e.category }}] {{ e.expenseDate | date:'shortDate' }}</span>
                          <span class="item-subtitle">{{ e.description }} (Cost: \${{ e.amount }} + {{ e.markupPercent }}%)</span>
                        </div>
                        <span class="item-amount">\${{ e.billedAmount | number:'1.2-2' }}</span>
                      </div>
                    } @empty {
                      <p class="empty-sub">No approved billable expenses for this project.</p>
                    }
                  </div>
                </div>
              </div>

              <!-- INVOICE TOTAL PREVIEW & GENERATE -->
              <div class="invoice-summary-bar">
                <div class="summary-details">
                  <div class="summary-item">
                    <span class="label">Labor:</span>
                    <span class="val">\${{ calculateSelectedLabor() | number:'1.2-2' }}</span>
                  </div>
                  <div class="summary-item">
                    <span class="label">Milestones:</span>
                    <span class="val">\${{ calculateSelectedMilestones() | number:'1.2-2' }}</span>
                  </div>
                  <div class="summary-item">
                    <span class="label">Expenses:</span>
                    <span class="val">\${{ calculateSelectedExpenses() | number:'1.2-2' }}</span>
                  </div>
                  <div class="summary-item grand-total">
                    <span class="label">Total Invoice:</span>
                    <span class="val">\${{ calculateGrandTotal() | number:'1.2-2' }}</span>
                  </div>
                </div>

                <div class="invoice-actions">
                  <input
                    type="text"
                    class="invoice-notes-input"
                    placeholder="Invoice memo / purchase order note..."
                    [(ngModel)]="invoiceNotes"
                  />
                  <button
                    class="btn btn-success btn-lg"
                    [disabled]="calculateGrandTotal() <= 0 || isGeneratingInvoice"
                    (click)="generateInvoice()"
                  >
                    @if (isGeneratingInvoice) {
                      <span>Generating...</span>
                    } @else {
                      <span>🧾 Generate Invoice (\${{ calculateGrandTotal() | number:'1.2-2' }})</span>
                    }
                  </button>
                </div>
              </div>
            }
          </div>
        </div>
      }

      <!-- LOG TIMESHEET MODAL -->
      @if (showLogTimesheetModal()) {
        <div class="modal-overlay" (click)="closeLogTimesheetModal()">
          <div class="modal-card" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>⏱️ Log Consultant Hours</h2>
              <button class="modal-close" (click)="closeLogTimesheetModal()">✕</button>
            </div>
            <form (ngSubmit)="saveTimesheet()">
              <div class="modal-body">
                <div class="form-group">
                  <label>Project *</label>
                  <select [(ngModel)]="newTimesheet.projectId" name="projectId" required (change)="onTimesheetProjectChange()">
                    <option value="">Select Project</option>
                    @for (p of projects(); track p.id) {
                      <option [value]="p.id">[{{ p.projectCode }}] {{ p.name }}</option>
                    }
                  </select>
                </div>

                <div class="form-row">
                  <div class="form-group">
                    <label>Work Date *</label>
                    <input type="date" [(ngModel)]="newTimesheet.workDate" name="workDate" required />
                  </div>
                  <div class="form-group">
                    <label>Hours Spent *</label>
                    <input type="number" step="0.25" min="0.25" max="24" [(ngModel)]="newTimesheet.hours" name="hours" required />
                  </div>
                </div>

                <div class="form-row">
                  <div class="form-group checkbox-group">
                    <label class="checkbox-label">
                      <input type="checkbox" [(ngModel)]="newTimesheet.isBillable" name="isBillable" />
                      Client Billable
                    </label>
                  </div>
                  <div class="form-group">
                    <label>Override Billing Rate ($/hr)</label>
                    <input type="number" step="1" [(ngModel)]="newTimesheet.overrideHourlyBillingRate" name="overrideRate" placeholder="Leave empty for project default" />
                  </div>
                </div>

                <div class="form-group">
                  <label>Description of Work *</label>
                  <textarea rows="3" [(ngModel)]="newTimesheet.description" name="description" required placeholder="Detail specific tasks, code reviews, design sessions, etc."></textarea>
                </div>
              </div>
              <div class="modal-footer">
                <button type="button" class="btn btn-secondary" (click)="closeLogTimesheetModal()">Cancel</button>
                <button type="submit" class="btn btn-primary" [disabled]="!isTimesheetValid()">Log Hours</button>
              </div>
            </form>
          </div>
        </div>
      }

      <!-- LOG EXPENSE MODAL -->
      @if (showLogExpenseModal()) {
        <div class="modal-overlay" (click)="closeLogExpenseModal()">
          <div class="modal-card" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>💸 Submit Project Expense Claim</h2>
              <button class="modal-close" (click)="closeLogExpenseModal()">✕</button>
            </div>
            <form (ngSubmit)="saveExpense()">
              <div class="modal-body">
                <div class="form-group">
                  <label>Project *</label>
                  <select [(ngModel)]="newExpense.projectId" name="expenseProjectId" required>
                    <option value="">Select Project</option>
                    @for (p of projects(); track p.id) {
                      <option [value]="p.id">[{{ p.projectCode }}] {{ p.name }}</option>
                    }
                  </select>
                </div>

                <div class="form-row">
                  <div class="form-group">
                    <label>Expense Date *</label>
                    <input type="date" [(ngModel)]="newExpense.expenseDate" name="expenseDate" required />
                  </div>
                  <div class="form-group">
                    <label>Category *</label>
                    <select [(ngModel)]="newExpense.category" name="category" required>
                      <option value="Travel">Travel & Lodging</option>
                      <option value="Meals">Meals & Entertainment</option>
                      <option value="Software">Software & Cloud Licenses</option>
                      <option value="Supplies">Hardware & Supplies</option>
                      <option value="Other">Other Expenses</option>
                    </select>
                  </div>
                </div>

                <div class="form-row">
                  <div class="form-group">
                    <label>Amount Incurred ($) *</label>
                    <input type="number" step="0.01" min="0.01" [(ngModel)]="newExpense.amount" name="amount" required />
                  </div>
                  <div class="form-group">
                    <label>Client Markup (%)</label>
                    <input type="number" step="0.5" min="0" [(ngModel)]="newExpense.markupPercent" name="markupPercent" placeholder="0" />
                  </div>
                </div>

                <div class="form-group checkbox-group">
                  <label class="checkbox-label">
                    <input type="checkbox" [(ngModel)]="newExpense.isClientBillable" name="isClientBillable" />
                    Billable to Client (Reimbursable)
                  </label>
                </div>

                <div class="form-group">
                  <label>Description & Purpose *</label>
                  <textarea rows="2" [(ngModel)]="newExpense.description" name="expenseDescription" required placeholder="Justification for this project expense..."></textarea>
                </div>
              </div>
              <div class="modal-footer">
                <button type="button" class="btn btn-secondary" (click)="closeLogExpenseModal()">Cancel</button>
                <button type="submit" class="btn btn-primary" [disabled]="!isExpenseValid()">Submit Expense</button>
              </div>
            </form>
          </div>
        </div>
      }

      <!-- REJECT DIALOG -->
      @if (showRejectDialog()) {
        <div class="modal-overlay" (click)="closeRejectDialog()">
          <div class="modal-card modal-sm" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>⚠️ Reject Item</h2>
              <button class="modal-close" (click)="closeRejectDialog()">✕</button>
            </div>
            <div class="modal-body">
              <p>Please specify why this {{ rejectTarget.type }} entry is being rejected:</p>
              <textarea
                rows="3"
                class="form-control"
                [(ngModel)]="rejectTarget.reason"
                placeholder="Reason for rejection (e.g. incorrect hours, missing receipt)..."
              ></textarea>
            </div>
            <div class="modal-footer">
              <button class="btn btn-secondary" (click)="closeRejectDialog()">Cancel</button>
              <button
                class="btn btn-danger"
                [disabled]="!rejectTarget.reason.trim()"
                (click)="confirmReject()"
              >
                Confirm Rejection
              </button>
            </div>
          </div>
        </div>
      }

      <!-- INVOICE SUCCESS MODAL -->
      @if (showInvoiceSuccessModal()) {
        <div class="modal-overlay" (click)="closeInvoiceSuccessModal()">
          <div class="modal-card modal-md" (click)="$event.stopPropagation()">
            <div class="modal-header modal-header-success">
              <h2>🎉 Invoice Generated Successfully!</h2>
              <button class="modal-close" (click)="closeInvoiceSuccessModal()">✕</button>
            </div>
            <div class="modal-body invoice-success-body">
              <div class="success-icon-large">✅</div>
              <h3 class="invoice-ref-title">Reference: {{ latestInvoiceResult?.invoiceReferenceCode }}</h3>
              <p class="invoice-ref-subtitle">Generated for {{ latestInvoiceResult?.clientName }} ({{ latestInvoiceResult?.projectCode }})</p>

              <div class="invoice-summary-card">
                <div class="stat-line">
                  <span>Billed Timesheets:</span>
                  <b>{{ latestInvoiceResult?.billedTimesheetsCount }} entries (\${{ latestInvoiceResult?.totalLaborAmount | number:'1.2-2' }})</b>
                </div>
                <div class="stat-line">
                  <span>Billed Milestones:</span>
                  <b>{{ latestInvoiceResult?.billedMilestonesCount }} milestones (\${{ latestInvoiceResult?.totalMilestoneAmount | number:'1.2-2' }})</b>
                </div>
                <div class="stat-line">
                  <span>Billed Expenses:</span>
                  <b>{{ latestInvoiceResult?.billedExpensesCount }} claims (\${{ latestInvoiceResult?.totalExpenseAmount | number:'1.2-2' }})</b>
                </div>
                <div class="stat-line total-line">
                  <span>Total Invoiced:</span>
                  <b class="text-success">\${{ latestInvoiceResult?.totalInvoiceAmount | number:'1.2-2' }}</b>
                </div>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-primary" (click)="closeInvoiceSuccessModal()">Done</button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .timesheet-container {
      padding: 1.5rem;
      max-width: 1600px;
      margin: 0 auto;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1.5rem;
    }

    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 1rem;
    }

    .module-icon {
      font-size: 2.2rem;
      background: #eff6ff;
      border-radius: 12px;
      padding: 0.5rem;
      box-shadow: 0 2px 4px rgba(0,0,0,0.05);
    }

    .page-title {
      font-size: 1.5rem;
      font-weight: 700;
      color: #1e293b;
      margin: 0;
    }

    .page-subtitle {
      color: #64748b;
      margin: 0.25rem 0 0;
      font-size: 0.875rem;
    }

    .header-actions {
      display: flex;
      gap: 0.75rem;
    }

    .tabs-nav {
      display: flex;
      gap: 0.5rem;
      border-bottom: 2px solid #e2e8f0;
      margin-bottom: 1.5rem;
    }

    .tab-btn {
      background: transparent;
      border: none;
      padding: 0.75rem 1.25rem;
      font-size: 0.95rem;
      font-weight: 600;
      color: #64748b;
      cursor: pointer;
      border-bottom: 3px solid transparent;
      margin-bottom: -2px;
      display: flex;
      align-items: center;
      gap: 0.5rem;
      transition: all 0.2s ease;
    }

    .tab-btn:hover {
      color: #2563eb;
    }

    .tab-btn.active {
      color: #2563eb;
      border-bottom-color: #2563eb;
    }

    .tab-badge {
      background: #f1f5f9;
      color: #475569;
      padding: 0.15rem 0.5rem;
      border-radius: 999px;
      font-size: 0.75rem;
    }

    .tab-btn.active .tab-badge {
      background: #eff6ff;
      color: #2563eb;
    }

    .stats-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }

    .stat-card {
      background: white;
      border-radius: 12px;
      padding: 1.25rem;
      border: 1px solid #e2e8f0;
      display: flex;
      flex-direction: column;
      box-shadow: 0 1px 3px rgba(0,0,0,0.02);
    }

    .stat-card.stat-info { border-left: 4px solid #0284c7; }
    .stat-card.stat-success { border-left: 4px solid #10b981; }
    .stat-card.stat-warning { border-left: 4px solid #f59e0b; }

    .stat-label {
      font-size: 0.8rem;
      text-transform: uppercase;
      font-weight: 600;
      color: #64748b;
      letter-spacing: 0.05em;
    }

    .stat-value {
      font-size: 1.75rem;
      font-weight: 700;
      color: #0f172a;
      margin: 0.25rem 0;
    }

    .stat-desc {
      font-size: 0.775rem;
      color: #94a3b8;
    }

    .filter-bar {
      display: flex;
      gap: 1.25rem;
      background: white;
      padding: 1rem 1.25rem;
      border-radius: 10px;
      border: 1px solid #e2e8f0;
      margin-bottom: 1rem;
      align-items: center;
      flex-wrap: wrap;
    }

    .filter-group {
      display: flex;
      align-items: center;
      gap: 0.5rem;
    }

    .filter-group label {
      font-size: 0.85rem;
      font-weight: 600;
      color: #475569;
    }

    .filter-group select {
      padding: 0.4rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      font-size: 0.85rem;
      background: white;
    }

    .card {
      background: white;
      border-radius: 12px;
      border: 1px solid #e2e8f0;
      box-shadow: 0 1px 3px rgba(0,0,0,0.02);
    }

    .table-responsive {
      overflow-x: auto;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
    }

    .data-table th {
      background: #f8fafc;
      padding: 0.85rem 1rem;
      font-size: 0.75rem;
      text-transform: uppercase;
      font-weight: 700;
      color: #475569;
      border-bottom: 1px solid #e2e8f0;
    }

    .data-table td {
      padding: 0.85rem 1rem;
      font-size: 0.875rem;
      border-bottom: 1px solid #f1f5f9;
      color: #334155;
    }

    .data-table tr:hover {
      background: #f8fafc;
    }

    .font-medium { font-weight: 500; }
    .font-bold { font-weight: 700; }
    .text-success { color: #10b981; }
    .text-muted { color: #64748b; }
    .small { font-size: 0.75rem; }

    .project-cell {
      display: flex;
      flex-direction: column;
      gap: 0.2rem;
    }

    .code-badge {
      font-family: monospace;
      font-size: 0.75rem;
      background: #f1f5f9;
      padding: 0.1rem 0.4rem;
      border-radius: 4px;
      color: #0284c7;
      font-weight: 600;
      display: inline-block;
      width: fit-content;
    }

    .proj-name {
      font-weight: 600;
      color: #1e293b;
    }

    .hours-badge {
      font-weight: 700;
      color: #1e293b;
      background: #f1f5f9;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
    }

    .category-badge {
      background: #eff6ff;
      color: #1d4ed8;
      padding: 0.2rem 0.5rem;
      border-radius: 6px;
      font-size: 0.8rem;
      font-weight: 600;
    }

    .desc-cell {
      max-width: 260px;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .rejection-note {
      font-size: 0.75rem;
      color: #ef4444;
      margin-top: 0.25rem;
    }

    .badge {
      padding: 0.2rem 0.5rem;
      border-radius: 999px;
      font-size: 0.75rem;
      font-weight: 600;
    }

    .badge-success { background: #dcfce7; color: #166534; }
    .badge-secondary { background: #f1f5f9; color: #64748b; }

    .status-badge {
      padding: 0.25rem 0.6rem;
      border-radius: 999px;
      font-size: 0.75rem;
      font-weight: 600;
      display: inline-block;
    }

    .status-draft { background: #f1f5f9; color: #475569; }
    .status-submitted { background: #fef3c7; color: #92400e; }
    .status-approved { background: #dbeafe; color: #1e40af; }
    .status-rejected { background: #fee2e2; color: #991b1b; }
    .status-billed { background: #dcfce7; color: #166534; }

    .actions-cell {
      display: flex;
      gap: 0.35rem;
      align-items: center;
    }

    .btn-action {
      border: none;
      padding: 0.3rem 0.6rem;
      border-radius: 6px;
      cursor: pointer;
      font-size: 0.8rem;
      transition: all 0.2s;
    }

    .btn-submit { background: #eff6ff; color: #2563eb; }
    .btn-submit:hover { background: #dbeafe; }
    .btn-approve { background: #dcfce7; color: #166534; }
    .btn-approve:hover { background: #bbf7d0; }
    .btn-reject { background: #fee2e2; color: #991b1b; }
    .btn-reject:hover { background: #fecaca; }

    .empty-state {
      text-align: center;
      padding: 3rem 1rem !important;
      color: #94a3b8;
    }

    .empty-icon {
      font-size: 2.5rem;
      display: block;
      margin-bottom: 0.5rem;
    }

    /* INVOICING PANEL */
    .invoicing-panel {
      padding: 1.5rem;
    }

    .panel-header h3 {
      margin: 0;
      font-size: 1.25rem;
      color: #1e293b;
    }

    .panel-header p {
      margin: 0.35rem 0 1.25rem;
      color: #64748b;
      font-size: 0.875rem;
    }

    .project-selector-row {
      display: flex;
      align-items: center;
      gap: 1rem;
      margin-bottom: 1.5rem;
      background: #f8fafc;
      padding: 1rem;
      border-radius: 8px;
    }

    .project-selector-row label {
      font-weight: 600;
      color: #334155;
    }

    .project-selector-row select {
      padding: 0.5rem 1rem;
      font-size: 0.95rem;
      border-radius: 6px;
      border: 1px solid #cbd5e1;
      min-width: 350px;
    }

    .billing-sections-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
      gap: 1.25rem;
      margin-bottom: 1.5rem;
    }

    .billing-sub-card {
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 1rem;
      background: #ffffff;
      display: flex;
      flex-direction: column;
    }

    .sub-card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 0.75rem;
      padding-bottom: 0.5rem;
      border-bottom: 1px solid #f1f5f9;
    }

    .sub-card-header h4 {
      margin: 0;
      font-size: 0.95rem;
      color: #1e293b;
    }

    .btn-link {
      background: transparent;
      border: none;
      color: #2563eb;
      font-size: 0.75rem;
      cursor: pointer;
      font-weight: 600;
    }

    .items-list {
      max-height: 280px;
      overflow-y: auto;
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .billing-item-row {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.6rem;
      border-radius: 6px;
      border: 1px solid #f1f5f9;
      background: #fafafa;
      transition: all 0.2s;
    }

    .billing-item-row.selected {
      background: #eff6ff;
      border-color: #93c5fd;
    }

    .item-info {
      display: flex;
      flex-direction: column;
      flex: 1;
      overflow: hidden;
    }

    .item-title {
      font-weight: 600;
      font-size: 0.85rem;
      color: #1e293b;
    }

    .item-subtitle {
      font-size: 0.75rem;
      color: #64748b;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .item-amount {
      font-weight: 700;
      font-size: 0.9rem;
      color: #0f172a;
    }

    .empty-sub {
      color: #94a3b8;
      font-size: 0.85rem;
      text-align: center;
      padding: 2rem 0;
      margin: 0;
    }

    .invoice-summary-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      background: #f8fafc;
      padding: 1.25rem;
      border-radius: 10px;
      border: 1px solid #e2e8f0;
      flex-wrap: wrap;
      gap: 1rem;
    }

    .summary-details {
      display: flex;
      gap: 1.5rem;
      align-items: center;
      flex-wrap: wrap;
    }

    .summary-item {
      display: flex;
      flex-direction: column;
    }

    .summary-item .label {
      font-size: 0.75rem;
      text-transform: uppercase;
      color: #64748b;
      font-weight: 600;
    }

    .summary-item .val {
      font-size: 1.1rem;
      font-weight: 700;
      color: #1e293b;
    }

    .summary-item.grand-total .val {
      font-size: 1.4rem;
      color: #166534;
    }

    .invoice-actions {
      display: flex;
      gap: 0.75rem;
      align-items: center;
      flex: 1;
      justify-content: flex-end;
      min-width: 320px;
    }

    .invoice-notes-input {
      flex: 1;
      max-width: 320px;
      padding: 0.6rem 0.85rem;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      font-size: 0.85rem;
    }

    /* BUTTONS */
    .btn {
      padding: 0.5rem 1rem;
      border-radius: 6px;
      font-size: 0.875rem;
      font-weight: 600;
      border: none;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
      transition: all 0.2s;
    }

    .btn:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }

    .btn-primary { background: #2563eb; color: white; }
    .btn-primary:hover:not(:disabled) { background: #1d4ed8; }
    .btn-secondary { background: white; border: 1px solid #cbd5e1; color: #334155; }
    .btn-secondary:hover:not(:disabled) { background: #f8fafc; }
    .btn-success { background: #10b981; color: white; }
    .btn-success:hover:not(:disabled) { background: #059669; }
    .btn-danger { background: #ef4444; color: white; }
    .btn-danger:hover:not(:disabled) { background: #dc2626; }
    .btn-lg { padding: 0.65rem 1.4rem; font-size: 1rem; }

    /* MODAL */
    .modal-overlay {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.6);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 1rem;
    }

    .modal-card {
      background: white;
      border-radius: 12px;
      width: 100%;
      max-width: 580px;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
      overflow: hidden;
    }

    .modal-card.modal-sm { max-width: 440px; }
    .modal-card.modal-md { max-width: 500px; }

    .modal-header {
      padding: 1.25rem 1.5rem;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .modal-header h2 {
      margin: 0;
      font-size: 1.15rem;
      color: #1e293b;
    }

    .modal-header-success {
      background: #f0fdf4;
      border-bottom-color: #bbf7d0;
    }

    .modal-close {
      background: transparent;
      border: none;
      font-size: 1.2rem;
      cursor: pointer;
      color: #94a3b8;
    }

    .modal-body {
      padding: 1.5rem;
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .modal-footer {
      padding: 1rem 1.5rem;
      border-top: 1px solid #e2e8f0;
      display: flex;
      justify-content: flex-end;
      gap: 0.75rem;
      background: #f8fafc;
    }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 0.35rem;
    }

    .form-group label {
      font-size: 0.85rem;
      font-weight: 600;
      color: #334155;
    }

    .form-group input,
    .form-group select,
    .form-group textarea,
    .form-control {
      padding: 0.5rem 0.75rem;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      font-size: 0.9rem;
      font-family: inherit;
    }

    .form-row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1rem;
    }

    .checkbox-group {
      justify-content: center;
    }

    .checkbox-label {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.9rem;
      color: #334155;
      cursor: pointer;
      font-weight: 500;
    }

    /* INVOICE SUCCESS MODAL */
    .invoice-success-body {
      text-align: center;
      padding: 2rem 1.5rem;
    }

    .success-icon-large {
      font-size: 3.5rem;
      margin-bottom: 0.5rem;
    }

    .invoice-ref-title {
      font-size: 1.3rem;
      color: #1e293b;
      margin: 0;
    }

    .invoice-ref-subtitle {
      color: #64748b;
      font-size: 0.9rem;
      margin: 0.3rem 0 1.5rem;
    }

    .invoice-summary-card {
      background: #f8fafc;
      border-radius: 8px;
      padding: 1rem;
      text-align: left;
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
      border: 1px solid #e2e8f0;
    }

    .stat-line {
      display: flex;
      justify-content: space-between;
      font-size: 0.875rem;
      color: #475569;
    }

    .total-line {
      margin-top: 0.5rem;
      padding-top: 0.5rem;
      border-top: 1px dashed #cbd5e1;
      font-size: 1rem;
      font-weight: 700;
    }
  `]
})
export class TimesheetManagementComponent implements OnInit {
  private readonly servicesService = inject(ServicesService);
  private readonly toastService = inject(ToastService);

  readonly TimesheetStatus = TimesheetStatus;
  readonly ExpenseClaimStatus = ExpenseClaimStatus;
  readonly MilestoneStatus = MilestoneStatus;

  activeTab = signal<'timesheets' | 'expenses' | 'invoicing'>('timesheets');
  timesheets = signal<TimesheetEntry[]>([]);
  expenses = signal<ProjectExpenseClaim[]>([]);
  projects = signal<Project[]>([]);

  filterProjectId = '';
  filterTimesheetStatus: TimesheetStatus | null = null;
  filterExpenseProjectId = '';
  filterExpenseStatus: ExpenseClaimStatus | null = null;

  showLogTimesheetModal = signal<boolean>(false);
  showLogExpenseModal = signal<boolean>(false);
  showRejectDialog = signal<boolean>(false);
  showInvoiceSuccessModal = signal<boolean>(false);

  rejectTarget = {
    type: 'timesheet' as 'timesheet' | 'expense',
    id: '',
    reason: ''
  };

  newTimesheet: LogTimesheetRequest = {
    projectId: '',
    workDate: new Date().toISOString().substring(0, 10),
    hours: 8,
    isBillable: true,
    description: '',
    overrideHourlyBillingRate: undefined
  };

  newExpense: CreateExpenseClaimRequest = {
    projectId: '',
    expenseDate: new Date().toISOString().substring(0, 10),
    category: 'Travel',
    amount: 0,
    currency: 'USD',
    isClientBillable: true,
    markupPercent: 0,
    description: ''
  };

  // Invoicing Wizard State
  invoicingProjectId = '';
  selectedInvoicingProject: Project | null = null;
  unbilledTimesheets: TimesheetEntry[] = [];
  unbilledMilestones: ProjectMilestone[] = [];
  unbilledExpenses: ProjectExpenseClaim[] = [];
  selectedTimesheetIds = new Set<string>();
  selectedMilestoneIds = new Set<string>();
  selectedExpenseIds = new Set<string>();
  invoiceNotes = '';
  isGeneratingInvoice = false;
  latestInvoiceResult: ServiceInvoiceResult | null = null;

  ngOnInit(): void {
    this.refreshAll();
  }

  setActiveTab(tab: 'timesheets' | 'expenses' | 'invoicing'): void {
    this.activeTab.set(tab);
    if (tab === 'invoicing' && this.projects().length > 0 && !this.invoicingProjectId) {
      this.invoicingProjectId = this.projects()[0].id;
      this.onInvoicingProjectChange();
    }
  }

  refreshAll(): void {
    this.loadProjects();
    this.loadTimesheets();
    this.loadExpenses();
  }

  loadProjects(): void {
    this.servicesService.getProjects().subscribe({
      next: (res) => {
        if (res.data) {
          this.projects.set(res.data);
          if (this.invoicingProjectId) {
            this.onInvoicingProjectChange();
          }
        }
      },
      error: () => this.toastService.error('Failed to load projects')
    });
  }

  loadTimesheets(): void {
    this.servicesService.getTimesheets(
      this.filterProjectId || undefined,
      undefined,
      this.filterTimesheetStatus ?? undefined
    ).subscribe({
      next: (res) => {
        if (res.data) {
          this.timesheets.set(res.data);
          if (this.activeTab() === 'invoicing') {
            this.refreshUnbilledForProject();
          }
        }
      },
      error: () => this.toastService.error('Failed to load timesheets')
    });
  }

  loadExpenses(): void {
    this.servicesService.getExpenses(
      this.filterExpenseProjectId || undefined,
      this.filterExpenseStatus ?? undefined
    ).subscribe({
      next: (res) => {
        if (res.data) {
          this.expenses.set(res.data);
          if (this.activeTab() === 'invoicing') {
            this.refreshUnbilledForProject();
          }
        }
      },
      error: () => this.toastService.error('Failed to load expense claims')
    });
  }

  // Stats
  getTotalHours(): number {
    return this.timesheets().reduce((sum, t) => sum + t.hours, 0);
  }

  getBillableHours(): number {
    return this.timesheets().filter(t => t.isBillable).reduce((sum, t) => sum + t.hours, 0);
  }

  getBillableRatio(): number {
    const total = this.getTotalHours();
    if (total === 0) return 0;
    return Math.round((this.getBillableHours() / total) * 100);
  }

  getPendingApprovalCount(): number {
    const pendingTimesheets = this.timesheets().filter(t => t.status === TimesheetStatus.Submitted).length;
    const pendingExpenses = this.expenses().filter(e => e.status === ExpenseClaimStatus.Submitted).length;
    return pendingTimesheets + pendingExpenses;
  }

  getBillableLaborValue(): number {
    return this.timesheets().filter(t => t.isBillable).reduce((sum, t) => sum + t.totalBillingAmount, 0);
  }

  getBillableExpensesTotal(): number {
    return this.expenses().filter(e => e.isClientBillable).reduce((sum, e) => sum + e.billedAmount, 0);
  }

  // Modals & Forms
  openLogTimesheetModal(): void {
    this.newTimesheet = {
      projectId: this.projects().length > 0 ? this.projects()[0].id : '',
      workDate: new Date().toISOString().substring(0, 10),
      hours: 8,
      isBillable: true,
      description: '',
      overrideHourlyBillingRate: undefined
    };
    this.showLogTimesheetModal.set(true);
  }

  closeLogTimesheetModal(): void {
    this.showLogTimesheetModal.set(false);
  }

  onTimesheetProjectChange(): void {
    // Project selected
  }

  isTimesheetValid(): boolean {
    return !!this.newTimesheet.projectId &&
           this.newTimesheet.hours > 0 &&
           !!this.newTimesheet.description.trim();
  }

  saveTimesheet(): void {
    if (!this.isTimesheetValid()) return;
    this.servicesService.logTimesheet(this.newTimesheet).subscribe({
      next: () => {
        this.toastService.success('Timesheet logged successfully');
        this.closeLogTimesheetModal();
        this.loadTimesheets();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to log timesheet')
    });
  }

  submitTimesheet(id: string): void {
    this.servicesService.submitTimesheet(id).subscribe({
      next: () => {
        this.toastService.success('Timesheet submitted for approval');
        this.loadTimesheets();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to submit timesheet')
    });
  }

  approveTimesheet(id: string): void {
    this.servicesService.approveTimesheet(id).subscribe({
      next: () => {
        this.toastService.success('Timesheet approved');
        this.loadTimesheets();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to approve timesheet')
    });
  }

  openLogExpenseModal(): void {
    this.newExpense = {
      projectId: this.projects().length > 0 ? this.projects()[0].id : '',
      expenseDate: new Date().toISOString().substring(0, 10),
      category: 'Travel',
      amount: 0,
      currency: 'USD',
      isClientBillable: true,
      markupPercent: 0,
      description: ''
    };
    this.showLogExpenseModal.set(true);
  }

  closeLogExpenseModal(): void {
    this.showLogExpenseModal.set(false);
  }

  isExpenseValid(): boolean {
    return !!this.newExpense.projectId &&
           this.newExpense.amount > 0 &&
           !!this.newExpense.description.trim();
  }

  saveExpense(): void {
    if (!this.isExpenseValid()) return;
    this.servicesService.logExpense(this.newExpense).subscribe({
      next: () => {
        this.toastService.success('Expense claim submitted');
        this.closeLogExpenseModal();
        this.loadExpenses();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to submit expense claim')
    });
  }

  submitExpense(id: string): void {
    this.servicesService.submitExpense(id).subscribe({
      next: () => {
        this.toastService.success('Expense submitted for approval');
        this.loadExpenses();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to submit expense')
    });
  }

  approveExpense(id: string): void {
    this.servicesService.approveExpense(id).subscribe({
      next: () => {
        this.toastService.success('Expense approved');
        this.loadExpenses();
      },
      error: (err) => this.toastService.error(err.error?.message || 'Failed to approve expense')
    });
  }

  openRejectDialog(type: 'timesheet' | 'expense', id: string): void {
    this.rejectTarget = { type, id, reason: '' };
    this.showRejectDialog.set(true);
  }

  closeRejectDialog(): void {
    this.showRejectDialog.set(false);
  }

  confirmReject(): void {
    if (!this.rejectTarget.reason.trim()) return;

    if (this.rejectTarget.type === 'timesheet') {
      this.servicesService.rejectTimesheet(this.rejectTarget.id, this.rejectTarget.reason).subscribe({
        next: () => {
          this.toastService.info('Timesheet rejected');
          this.closeRejectDialog();
          this.loadTimesheets();
        },
        error: (err) => this.toastService.error(err.error?.message || 'Failed to reject timesheet')
      });
    } else {
      this.servicesService.rejectExpense(this.rejectTarget.id, this.rejectTarget.reason).subscribe({
        next: () => {
          this.toastService.info('Expense rejected');
          this.closeRejectDialog();
          this.loadExpenses();
        },
        error: (err) => this.toastService.error(err.error?.message || 'Failed to reject expense')
      });
    }
  }

  // Invoicing Wizard
  openInvoiceModal(): void {
    this.setActiveTab('invoicing');
  }

  onInvoicingProjectChange(): void {
    this.selectedInvoicingProject = this.projects().find(p => p.id === this.invoicingProjectId) || null;
    this.selectedTimesheetIds.clear();
    this.selectedMilestoneIds.clear();
    this.selectedExpenseIds.clear();
    this.refreshUnbilledForProject();
  }

  refreshUnbilledForProject(): void {
    if (!this.selectedInvoicingProject) return;

    // Filter approved unbilled timesheets for this project
    this.unbilledTimesheets = this.timesheets().filter(
      t => t.projectId === this.invoicingProjectId &&
           t.status === TimesheetStatus.Approved &&
           t.isBillable &&
           !t.salesInvoiceId
    );

    // Milestones from project entity
    this.unbilledMilestones = (this.selectedInvoicingProject.milestones || []).filter(
      m => m.status === MilestoneStatus.Completed && !m.salesInvoiceId
    );

    // Filter approved unbilled client-billable expenses
    this.unbilledExpenses = this.expenses().filter(
      e => e.projectId === this.invoicingProjectId &&
           e.status === ExpenseClaimStatus.Approved &&
           e.isClientBillable &&
           !e.salesInvoiceId
    );

    // Auto-select all by default for convenience
    this.unbilledTimesheets.forEach(t => this.selectedTimesheetIds.add(t.id));
    this.unbilledMilestones.forEach(m => this.selectedMilestoneIds.add(m.id));
    this.unbilledExpenses.forEach(e => this.selectedExpenseIds.add(e.id));
  }

  toggleTimesheetSelection(id: string): void {
    if (this.selectedTimesheetIds.has(id)) {
      this.selectedTimesheetIds.delete(id);
    } else {
      this.selectedTimesheetIds.add(id);
    }
  }

  isAllTimesheetsSelected(): boolean {
    return this.unbilledTimesheets.length > 0 &&
           this.unbilledTimesheets.every(t => this.selectedTimesheetIds.has(t.id));
  }

  toggleAllTimesheets(): void {
    if (this.isAllTimesheetsSelected()) {
      this.selectedTimesheetIds.clear();
    } else {
      this.unbilledTimesheets.forEach(t => this.selectedTimesheetIds.add(t.id));
    }
  }

  toggleMilestoneSelection(id: string): void {
    if (this.selectedMilestoneIds.has(id)) {
      this.selectedMilestoneIds.delete(id);
    } else {
      this.selectedMilestoneIds.add(id);
    }
  }

  isAllMilestonesSelected(): boolean {
    return this.unbilledMilestones.length > 0 &&
           this.unbilledMilestones.every(m => this.selectedMilestoneIds.has(m.id));
  }

  toggleAllMilestones(): void {
    if (this.isAllMilestonesSelected()) {
      this.selectedMilestoneIds.clear();
    } else {
      this.unbilledMilestones.forEach(m => this.selectedMilestoneIds.add(m.id));
    }
  }

  toggleExpenseSelection(id: string): void {
    if (this.selectedExpenseIds.has(id)) {
      this.selectedExpenseIds.delete(id);
    } else {
      this.selectedExpenseIds.add(id);
    }
  }

  isAllExpensesSelected(): boolean {
    return this.unbilledExpenses.length > 0 &&
           this.unbilledExpenses.every(e => this.selectedExpenseIds.has(e.id));
  }

  toggleAllExpenses(): void {
    if (this.isAllExpensesSelected()) {
      this.selectedExpenseIds.clear();
    } else {
      this.unbilledExpenses.forEach(e => this.selectedExpenseIds.add(e.id));
    }
  }

  calculateSelectedLabor(): number {
    return this.unbilledTimesheets
      .filter(t => this.selectedTimesheetIds.has(t.id))
      .reduce((sum, t) => sum + t.totalBillingAmount, 0);
  }

  calculateSelectedMilestones(): number {
    return this.unbilledMilestones
      .filter(m => this.selectedMilestoneIds.has(m.id))
      .reduce((sum, m) => sum + m.milestoneAmount, 0);
  }

  calculateSelectedExpenses(): number {
    return this.unbilledExpenses
      .filter(e => this.selectedExpenseIds.has(e.id))
      .reduce((sum, e) => sum + e.billedAmount, 0);
  }

  calculateGrandTotal(): number {
    return this.calculateSelectedLabor() +
           this.calculateSelectedMilestones() +
           this.calculateSelectedExpenses();
  }

  generateInvoice(): void {
    if (!this.selectedInvoicingProject || this.calculateGrandTotal() <= 0) return;

    this.isGeneratingInvoice = true;
    const req: GenerateServiceInvoiceRequest = {
      timesheetIds: Array.from(this.selectedTimesheetIds),
      milestoneIds: Array.from(this.selectedMilestoneIds),
      expenseClaimIds: Array.from(this.selectedExpenseIds),
      invoiceNotes: this.invoiceNotes.trim() || undefined
    };

    this.servicesService.generateInvoice(this.selectedInvoicingProject.id, req).subscribe({
      next: (res) => {
        this.isGeneratingInvoice = false;
        if (res.data) {
          this.latestInvoiceResult = res.data;
          this.showInvoiceSuccessModal.set(true);
          this.refreshAll();
        }
      },
      error: (err) => {
        this.isGeneratingInvoice = false;
        this.toastService.error(err.error?.message || 'Failed to generate invoice');
      }
    });
  }

  closeInvoiceSuccessModal(): void {
    this.showInvoiceSuccessModal.set(false);
  }

  // Helpers
  getTimesheetStatusText(status: TimesheetStatus): string {
    switch (status) {
      case TimesheetStatus.Draft: return 'Draft';
      case TimesheetStatus.Submitted: return 'Submitted';
      case TimesheetStatus.Approved: return 'Approved';
      case TimesheetStatus.Rejected: return 'Rejected';
      case TimesheetStatus.Billed: return 'Billed';
      default: return 'Unknown';
    }
  }

  getTimesheetStatusClass(status: TimesheetStatus): string {
    switch (status) {
      case TimesheetStatus.Draft: return 'status-draft';
      case TimesheetStatus.Submitted: return 'status-submitted';
      case TimesheetStatus.Approved: return 'status-approved';
      case TimesheetStatus.Rejected: return 'status-rejected';
      case TimesheetStatus.Billed: return 'status-billed';
      default: return '';
    }
  }

  getExpenseStatusText(status: ExpenseClaimStatus): string {
    switch (status) {
      case ExpenseClaimStatus.Draft: return 'Draft';
      case ExpenseClaimStatus.Submitted: return 'Submitted';
      case ExpenseClaimStatus.Approved: return 'Approved';
      case ExpenseClaimStatus.Rejected: return 'Rejected';
      case ExpenseClaimStatus.Billed: return 'Billed';
      default: return 'Unknown';
    }
  }

  getExpenseStatusClass(status: ExpenseClaimStatus): string {
    switch (status) {
      case ExpenseClaimStatus.Draft: return 'status-draft';
      case ExpenseClaimStatus.Submitted: return 'status-submitted';
      case ExpenseClaimStatus.Approved: return 'status-approved';
      case ExpenseClaimStatus.Rejected: return 'status-rejected';
      case ExpenseClaimStatus.Billed: return 'status-billed';
      default: return '';
    }
  }
}
