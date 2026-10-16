import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PayrollService } from '../../core/services/payroll.service';
import { ToastService } from '../../core/services/toast.service';
import {
  EmployeeDto,
  CreateEmployeeRequest,
  EmploymentType,
  EmploymentStatus,
  TdsRegime,
  Gender,
  MaritalStatus,
  MarkAttendanceRequest,
  AttendanceStatus,
  LeaveApplicationRequest,
  LeaveType,
  PayrollRunSummaryDto,
  PayrollRunStatus,
  InitiatePayrollRunRequest,
  PayslipDto,
  TdsProjectionRequest,
  StatutoryReturn,
  StatutoryReturnType,
  StatutoryReturnRequest
} from '../../core/models/payroll.models';

@Component({
  selector: 'app-payroll-management',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="payroll-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">👥</span>
            <div>
              <h1 class="page-title">Payroll & HR Management</h1>
              <p class="page-subtitle">Multi-tier payroll processing, attendance & leave, statutory compliance (PF, ESI, PT, TDS), and payslips</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadAllData()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button *ngIf="activeTab === 'employees'" class="btn btn-primary" (click)="showNewEmployeeModal = true">
            <span class="icon">➕</span> Add Employee
          </button>
          <button *ngIf="activeTab === 'attendance'" class="btn btn-primary" (click)="showLeaveModal = true">
            <span class="icon">📝</span> Apply Leave
          </button>
          <button *ngIf="activeTab === 'payroll'" class="btn btn-primary" (click)="showNewRunModal = true">
            <span class="icon">⚡</span> Run Payroll
          </button>
          <button *ngIf="activeTab === 'statutory'" class="btn btn-primary" (click)="showNewReturnModal = true">
            <span class="icon">📑</span> Add Statutory Return
          </button>
        </div>
      </header>

      <!-- KPI METRIC CARDS -->
      <section class="kpi-grid">
        <div class="kpi-card">
          <div class="kpi-icon-wrapper blue">👥</div>
          <div class="kpi-content">
            <span class="kpi-label">Active Employees</span>
            <span class="kpi-value">{{ activeEmployeeCount() }}</span>
            <span class="kpi-subtext">Total headcount enrolled</span>
          </div>
        </div>

        <div class="kpi-card">
          <div class="kpi-icon-wrapper green">💵</div>
          <div class="kpi-content">
            <span class="kpi-label">Latest Payroll Run</span>
            <span class="kpi-value">₹{{ (latestRun()?.totalNetPayable || 0) | number:'1.2-2' }}</span>
            <span class="kpi-subtext">{{ latestRun()?.monthName || 'No run yet' }}</span>
          </div>
        </div>

        <div class="kpi-card">
          <div class="kpi-icon-wrapper purple">🏛️</div>
          <div class="kpi-content">
            <span class="kpi-label">Employer PF Contribution</span>
            <span class="kpi-value">₹{{ (latestRun()?.totalEmployerPfContribution || 0) | number:'1.2-2' }}</span>
            <span class="kpi-subtext">12% statutory share</span>
          </div>
        </div>

        <div class="kpi-card">
          <div class="kpi-icon-wrapper orange">📑</div>
          <div class="kpi-content">
            <span class="kpi-label">Pending Returns</span>
            <span class="kpi-value">{{ pendingReturns().length }}</span>
            <span class="kpi-subtext">PF / ESI / TDS due</span>
          </div>
        </div>
      </section>

      <!-- TABS -->
      <nav class="tabs-nav">
        <button class="tab-btn" [class.active]="activeTab === 'employees'" (click)="activeTab = 'employees'">
          👤 Employees ({{ employees().length }})
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'attendance'" (click)="activeTab = 'attendance'">
          📅 Attendance & Leaves
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'payroll'" (click)="activeTab = 'payroll'">
          ⚡ Payroll Runs ({{ payrollRuns().length }})
        </button>
        <button class="tab-btn" [class.active]="activeTab === 'statutory'" (click)="activeTab = 'statutory'">
          🏛️ Statutory & TDS Returns
        </button>
      </nav>

      <!-- TAB 1: EMPLOYEES -->
      <div *ngIf="activeTab === 'employees'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Employee Directory</h3>
            <div class="search-box">
              <input type="text" [(ngModel)]="employeeSearch" placeholder="Search employee code, name..." class="search-input" />
            </div>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Code</th>
                  <th>Full Name</th>
                  <th>Department</th>
                  <th>Designation</th>
                  <th>Type</th>
                  <th>Status</th>
                  <th>TDS Regime</th>
                  <th>Joined</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let emp of filteredEmployees()">
                  <td class="font-mono font-bold">{{ emp.employeeCode }}</td>
                  <td class="font-bold">{{ emp.fullName }}</td>
                  <td>{{ emp.department || '—' }}</td>
                  <td>{{ emp.designation || '—' }}</td>
                  <td>
                    <span class="badge" [class.badge-info]="emp.employmentType === 0">
                      {{ getEmploymentTypeName(emp.employmentType) }}
                    </span>
                  </td>
                  <td>
                    <span class="badge" [class.badge-success]="emp.status === 0" [class.badge-danger]="emp.status === 2">
                      {{ getStatusName(emp.status) }}
                    </span>
                  </td>
                  <td>
                    <span class="badge badge-purple">
                      {{ emp.tdsRegime === 1 ? 'New Regime' : 'Old Regime' }}
                    </span>
                  </td>
                  <td>{{ emp.joiningDate | date:'mediumDate' }}</td>
                  <td>
                    <button class="btn btn-xs btn-outline-danger" *ngIf="emp.status === 0" (click)="terminateEmployee(emp)">
                      Terminate
                    </button>
                  </td>
                </tr>
                <tr *ngIf="filteredEmployees().length === 0">
                  <td colspan="9" class="empty-state">No employees found.</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- TAB 2: ATTENDANCE & LEAVES -->
      <div *ngIf="activeTab === 'attendance'" class="tab-content">
        <div class="grid-2col">
          <!-- Mark Attendance Card -->
          <div class="card p-4">
            <h3 class="card-title">Quick Mark Attendance</h3>
            <div class="form-grid">
              <div class="form-group">
                <label>Employee</label>
                <select [(ngModel)]="quickAttendance.employeeId" class="form-control">
                  <option value="">Select Employee</option>
                  <option *ngFor="let e of employees()" [value]="e.id">{{ e.employeeCode }} - {{ e.fullName }}</option>
                </select>
              </div>
              <div class="form-group">
                <label>Date</label>
                <input type="date" [(ngModel)]="quickAttendance.attendanceDate" class="form-control" />
              </div>
              <div class="form-group">
                <label>Status</label>
                <select [(ngModel)]="quickAttendance.status" class="form-control">
                  <option [ngValue]="0">Present</option>
                  <option [ngValue]="1">Absent</option>
                  <option [ngValue]="2">Half Day</option>
                  <option [ngValue]="3">Weekly Off</option>
                  <option [ngValue]="4">Public Holiday</option>
                  <option [ngValue]="5">Leave</option>
                </select>
              </div>
              <div class="form-group">
                <label>Remarks</label>
                <input type="text" [(ngModel)]="quickAttendance.remarks" placeholder="Optional notes" class="form-control" />
              </div>
            </div>
            <div class="mt-3 text-right">
              <button class="btn btn-primary" (click)="submitAttendance()" [disabled]="!quickAttendance.employeeId">
                Save Attendance
              </button>
            </div>
          </div>

          <!-- Finalize Monthly Attendance -->
          <div class="card p-4">
            <h3 class="card-title">Finalize Monthly Attendance</h3>
            <p class="text-sm text-gray mb-3">Computes effective paid days = Present + Leave + Holidays + (HalfDays × 0.5) for the payroll run.</p>
            <div class="form-grid">
              <div class="form-group">
                <label>Employee</label>
                <select [(ngModel)]="finalizeEmployeeId" class="form-control">
                  <option value="">Select Employee</option>
                  <option *ngFor="let e of employees()" [value]="e.id">{{ e.employeeCode }} - {{ e.fullName }}</option>
                </select>
              </div>
              <div class="form-group">
                <label>Year</label>
                <input type="number" [(ngModel)]="finalizeYear" class="form-control" />
              </div>
              <div class="form-group">
                <label>Month</label>
                <select [(ngModel)]="finalizeMonth" class="form-control">
                  <option *ngFor="let m of [1,2,3,4,5,6,7,8,9,10,11,12]" [ngValue]="m">Month {{ m }}</option>
                </select>
              </div>
            </div>
            <div class="mt-3 text-right">
              <button class="btn btn-success" (click)="finalizeAttendance()" [disabled]="!finalizeEmployeeId">
                ⚡ Finalize & Lock
              </button>
            </div>
          </div>
        </div>
      </div>

      <!-- TAB 3: PAYROLL RUNS -->
      <div *ngIf="activeTab === 'payroll'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Monthly Payroll Processing</h3>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Run #</th>
                  <th>Month</th>
                  <th>Employees</th>
                  <th>Gross Earnings</th>
                  <th>Deductions</th>
                  <th>Net Payable</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let run of payrollRuns()">
                  <td class="font-mono font-bold">{{ run.runNumber }}</td>
                  <td class="font-bold">{{ run.monthName }}</td>
                  <td>{{ run.employeeCount }}</td>
                  <td class="font-mono">₹{{ run.totalGrossEarnings | number:'1.2-2' }}</td>
                  <td class="font-mono text-danger">₹{{ run.totalDeductions | number:'1.2-2' }}</td>
                  <td class="font-mono font-bold text-success">₹{{ run.totalNetPayable | number:'1.2-2' }}</td>
                  <td>
                    <span class="badge" [ngClass]="getRunStatusBadge(run.status)">
                      {{ getRunStatusName(run.status) }}
                    </span>
                  </td>
                  <td class="actions-cell">
                    <button class="btn btn-xs btn-outline-info" (click)="viewPayslips(run.id)">
                      Payslips
                    </button>
                    <button class="btn btn-xs btn-success" *ngIf="run.status === 1" (click)="approveRun(run.id)">
                      Approve
                    </button>
                    <button class="btn btn-xs btn-primary" *ngIf="run.status === 2" (click)="markPaid(run.id)">
                      Mark Paid
                    </button>
                  </td>
                </tr>
                <tr *ngIf="payrollRuns().length === 0">
                  <td colspan="8" class="empty-state">No payroll runs recorded. Click "Run Payroll" to start.</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>

        <!-- Payslips Modal / Drawer -->
        <div *ngIf="selectedRunPayslips().length > 0" class="card mt-4 p-4">
          <div class="table-header">
            <h3>Payslips Breakdown</h3>
            <button class="btn btn-xs btn-secondary" (click)="selectedRunPayslips.set([])">Close</button>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Employee</th>
                  <th>Paid Days</th>
                  <th>Basic</th>
                  <th>HRA</th>
                  <th>Gross</th>
                  <th>PF (12%)</th>
                  <th>ESI</th>
                  <th>TDS</th>
                  <th>LOP</th>
                  <th>Net Pay</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let slip of selectedRunPayslips()">
                  <td>{{ slip.employeeCode }} - {{ slip.employeeName }}</td>
                  <td>{{ slip.paidDays }}</td>
                  <td class="font-mono">₹{{ slip.basicPay | number:'1.2-2' }}</td>
                  <td class="font-mono">₹{{ slip.hra | number:'1.2-2' }}</td>
                  <td class="font-mono font-bold">₹{{ slip.grossEarnings | number:'1.2-2' }}</td>
                  <td class="font-mono text-danger">₹{{ slip.employeePf | number:'1.2-2' }}</td>
                  <td class="font-mono text-danger">₹{{ slip.employeeEsi | number:'1.2-2' }}</td>
                  <td class="font-mono text-danger">₹{{ slip.tdsDeducted | number:'1.2-2' }}</td>
                  <td class="font-mono text-danger">₹{{ slip.lopDeduction | number:'1.2-2' }}</td>
                  <td class="font-mono font-bold text-success">₹{{ slip.netPayable | number:'1.2-2' }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- TAB 4: STATUTORY & TDS -->
      <div *ngIf="activeTab === 'statutory'" class="tab-content">
        <div class="table-card">
          <div class="table-header">
            <h3>Statutory Challans & Returns (EPF, ESI, Professional Tax, TDS)</h3>
          </div>
          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Return Type</th>
                  <th>Period</th>
                  <th>Amount</th>
                  <th>Due Date</th>
                  <th>Status</th>
                  <th>Challan #</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let ret of pendingReturns()">
                  <td class="font-bold">{{ getReturnTypeBadge(ret.returnType) }}</td>
                  <td>{{ ret.month }}/{{ ret.year }}</td>
                  <td class="font-mono font-bold">₹{{ ret.amount | number:'1.2-2' }}</td>
                  <td>{{ ret.dueDate | date:'mediumDate' }}</td>
                  <td>
                    <span class="badge" [class.badge-warning]="ret.status === 0" [class.badge-success]="ret.status === 1">
                      {{ ret.status === 1 ? 'Filed' : 'Pending' }}
                    </span>
                  </td>
                  <td class="font-mono">{{ ret.challanNumber || '—' }}</td>
                  <td>
                    <button class="btn btn-xs btn-outline-success" *ngIf="ret.status === 0" (click)="fileReturn(ret)">
                      File Challan
                    </button>
                  </td>
                </tr>
                <tr *ngIf="pendingReturns().length === 0">
                  <td colspan="7" class="empty-state">No pending statutory returns. All compliance up to date!</td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <!-- NEW EMPLOYEE MODAL -->
      <div *ngIf="showNewEmployeeModal" class="modal-overlay">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Add New Employee</h3>
            <button class="close-btn" (click)="showNewEmployeeModal = false">✕</button>
          </div>
          <div class="modal-body form-grid">
            <div class="form-group">
              <label>Employee Code *</label>
              <input type="text" [(ngModel)]="newEmployee.employeeCode" placeholder="EMP-001" class="form-control" />
            </div>
            <div class="form-group">
              <label>First Name *</label>
              <input type="text" [(ngModel)]="newEmployee.firstName" class="form-control" />
            </div>
            <div class="form-group">
              <label>Last Name *</label>
              <input type="text" [(ngModel)]="newEmployee.lastName" class="form-control" />
            </div>
            <div class="form-group">
              <label>Email</label>
              <input type="email" [(ngModel)]="newEmployee.email" class="form-control" />
            </div>
            <div class="form-group">
              <label>Department</label>
              <input type="text" [(ngModel)]="newEmployee.department" placeholder="Engineering, Sales..." class="form-control" />
            </div>
            <div class="form-group">
              <label>Designation</label>
              <input type="text" [(ngModel)]="newEmployee.designation" class="form-control" />
            </div>
            <div class="form-group">
              <label>Date of Birth</label>
              <input type="date" [(ngModel)]="newEmployee.dateOfBirth" class="form-control" />
            </div>
            <div class="form-group">
              <label>Joining Date</label>
              <input type="date" [(ngModel)]="newEmployee.joiningDate" class="form-control" />
            </div>
            <div class="form-group">
              <label>PAN Number (India TDS)</label>
              <input type="text" [(ngModel)]="newEmployee.panNumber" placeholder="ABCDE1234F" class="form-control" />
            </div>
            <div class="form-group">
              <label>TDS Tax Regime</label>
              <select [(ngModel)]="newEmployee.tdsRegime" class="form-control">
                <option [ngValue]="1">New Regime (Standard ₹75k + Low Slabs)</option>
                <option [ngValue]="0">Old Regime (80C/80D/HRA)</option>
              </select>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showNewEmployeeModal = false">Cancel</button>
            <button class="btn btn-primary" (click)="createEmployee()" [disabled]="!newEmployee.employeeCode || !newEmployee.firstName">
              Save Employee
            </button>
          </div>
        </div>
      </div>

      <!-- INITIATE PAYROLL RUN MODAL -->
      <div *ngIf="showNewRunModal" class="modal-overlay">
        <div class="modal-card">
          <div class="modal-header">
            <h3>Initiate Monthly Payroll Run</h3>
            <button class="close-btn" (click)="showNewRunModal = false">✕</button>
          </div>
          <div class="modal-body form-grid">
            <div class="form-group">
              <label>Year</label>
              <input type="number" [(ngModel)]="newRun.year" class="form-control" />
            </div>
            <div class="form-group">
              <label>Month</label>
              <select [(ngModel)]="newRun.month" class="form-control">
                <option *ngFor="let m of [1,2,3,4,5,6,7,8,9,10,11,12]" [ngValue]="m">Month {{ m }}</option>
              </select>
            </div>
            <div class="form-group full-width">
              <label>Remarks</label>
              <input type="text" [(ngModel)]="newRun.remarks" placeholder="e.g. Regular monthly payroll run" class="form-control" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="showNewRunModal = false">Cancel</button>
            <button class="btn btn-success" (click)="initiatePayrollRun()">Execute Payroll</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .payroll-container { padding: 1.5rem; max-width: 1400px; margin: 0 auto; }
    .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1.5rem; }
    .title-with-badge { display: flex; align-items: center; gap: 0.75rem; }
    .module-icon { font-size: 2rem; background: rgba(59, 130, 246, 0.1); padding: 0.5rem; border-radius: 0.5rem; }
    .page-title { font-size: 1.5rem; font-weight: 700; margin: 0; }
    .page-subtitle { color: #64748b; margin: 0.25rem 0 0; font-size: 0.875rem; }
    .header-actions { display: flex; gap: 0.5rem; }
    
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-bottom: 1.5rem; }
    .kpi-card { background: white; padding: 1.25rem; border-radius: 0.75rem; box-shadow: 0 1px 3px rgba(0,0,0,0.05); display: flex; align-items: center; gap: 1rem; border: 1px solid #e2e8f0; }
    .kpi-icon-wrapper { width: 48px; height: 48px; border-radius: 0.5rem; display: flex; align-items: center; justify-content: center; font-size: 1.5rem; }
    .kpi-icon-wrapper.blue { background: #eff6ff; color: #2563eb; }
    .kpi-icon-wrapper.green { background: #f0fdf4; color: #16a34a; }
    .kpi-icon-wrapper.purple { background: #faf5ff; color: #9333ea; }
    .kpi-icon-wrapper.orange { background: #fff7ed; color: #ea580c; }
    .kpi-content { display: flex; flex-direction: column; }
    .kpi-label { font-size: 0.75rem; color: #64748b; font-weight: 600; text-transform: uppercase; }
    .kpi-value { font-size: 1.25rem; font-weight: 700; color: #0f172a; margin: 0.25rem 0; }
    .kpi-subtext { font-size: 0.75rem; color: #94a3b8; }

    .tabs-nav { display: flex; gap: 0.5rem; border-bottom: 2px solid #e2e8f0; margin-bottom: 1.5rem; }
    .tab-btn { padding: 0.75rem 1.25rem; background: none; border: none; font-weight: 600; color: #64748b; cursor: pointer; border-bottom: 2px solid transparent; margin-bottom: -2px; }
    .tab-btn.active { color: #2563eb; border-bottom-color: #2563eb; }

    .table-card { background: white; border-radius: 0.75rem; border: 1px solid #e2e8f0; box-shadow: 0 1px 3px rgba(0,0,0,0.05); }
    .table-header { padding: 1rem 1.25rem; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #e2e8f0; }
    .table-header h3 { margin: 0; font-size: 1rem; font-weight: 600; }
    .search-input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 0.375rem; font-size: 0.875rem; width: 250px; }
    .data-table { width: 100%; border-collapse: collapse; text-align: left; font-size: 0.875rem; }
    .data-table th { padding: 0.75rem 1rem; background: #f8fafc; font-weight: 600; color: #475569; border-bottom: 1px solid #e2e8f0; }
    .data-table td { padding: 0.75rem 1rem; border-bottom: 1px solid #f1f5f9; }
    .data-table tr:hover { background: #f8fafc; }

    .badge { padding: 0.25rem 0.5rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; }
    .badge-info { background: #e0f2fe; color: #0369a1; }
    .badge-success { background: #dcfce7; color: #15803d; }
    .badge-danger { background: #fee2e2; color: #b91c1c; }
    .badge-warning { background: #fef3c7; color: #b45309; }
    .badge-purple { background: #f3e8ff; color: #7e22ce; }

    .btn { padding: 0.5rem 1rem; border-radius: 0.375rem; font-weight: 600; font-size: 0.875rem; cursor: pointer; border: 1px solid transparent; display: inline-flex; align-items: center; gap: 0.375rem; }
    .btn-primary { background: #2563eb; color: white; }
    .btn-secondary { background: white; border-color: #cbd5e1; color: #334155; }
    .btn-success { background: #16a34a; color: white; }
    .btn-xs { padding: 0.25rem 0.5rem; font-size: 0.75rem; }
    .btn-outline-info { background: white; border-color: #0284c7; color: #0284c7; }
    .btn-outline-danger { background: white; border-color: #dc2626; color: #dc2626; }
    .btn-outline-success { background: white; border-color: #16a34a; color: #16a34a; }

    .grid-2col { display: grid; grid-template-columns: 1fr 1fr; gap: 1.5rem; }
    .card { background: white; border-radius: 0.75rem; border: 1px solid #e2e8f0; }
    .p-4 { padding: 1.5rem; }
    .form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; }
    .form-group { display: flex; flex-direction: column; gap: 0.375rem; }
    .form-group.full-width { grid-column: span 2; }
    .form-group label { font-size: 0.75rem; font-weight: 600; color: #475569; }
    .form-control { padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 0.375rem; font-size: 0.875rem; }

    .modal-overlay { position: fixed; inset: 0; background: rgba(0,0,0,0.5); display: flex; align-items: center; justify-content: center; z-index: 50; }
    .modal-card { background: white; border-radius: 0.75rem; width: 600px; max-width: 90vw; max-height: 90vh; overflow-y: auto; }
    .modal-header { padding: 1rem 1.25rem; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #e2e8f0; }
    .modal-body { padding: 1.25rem; }
    .modal-footer { padding: 1rem 1.25rem; display: flex; justify-content: flex-end; gap: 0.5rem; border-top: 1px solid #e2e8f0; }
    .close-btn { background: none; border: none; font-size: 1.25rem; cursor: pointer; color: #64748b; }
    .font-mono { font-family: monospace; }
    .font-bold { font-weight: 600; }
    .text-success { color: #16a34a; }
    .text-danger { color: #dc2626; }
    .text-gray { color: #64748b; }
    .text-right { text-align: right; }
    .mt-3 { margin-top: 0.75rem; }
    .mt-4 { margin-top: 1rem; }
    .mb-3 { margin-bottom: 0.75rem; }
    .empty-state { text-align: center; color: #94a3b8; padding: 2rem !important; }
  `]
})
export class PayrollManagementComponent implements OnInit {
  private readonly payrollService = inject(PayrollService);
  private readonly toast = inject(ToastService);

  activeTab: 'employees' | 'attendance' | 'payroll' | 'statutory' = 'employees';

  // State
  employees = signal<EmployeeDto[]>([]);
  payrollRuns = signal<PayrollRunSummaryDto[]>([]);
  pendingReturns = signal<StatutoryReturn[]>([]);
  selectedRunPayslips = signal<PayslipDto[]>([]);

  employeeSearch = '';
  showNewEmployeeModal = false;
  showLeaveModal = false;
  showNewRunModal = false;
  showNewReturnModal = false;

  // Form objects
  newEmployee: CreateEmployeeRequest = {
    employeeCode: '',
    firstName: '',
    lastName: '',
    dateOfBirth: '1995-01-01',
    joiningDate: new Date().toISOString().split('T')[0],
    gender: Gender.Male,
    maritalStatus: MaritalStatus.Single,
    employmentType: EmploymentType.Permanent,
    tdsRegime: TdsRegime.NewRegime
  };

  quickAttendance: MarkAttendanceRequest = {
    employeeId: '',
    attendanceDate: new Date().toISOString().split('T')[0],
    status: AttendanceStatus.Present
  };

  finalizeEmployeeId = '';
  finalizeYear = new Date().getFullYear();
  finalizeMonth = new Date().getMonth() + 1;

  newRun: InitiatePayrollRunRequest = {
    year: new Date().getFullYear(),
    month: new Date().getMonth() + 1,
    remarks: 'Regular payroll processing'
  };

  ngOnInit() {
    this.loadAllData();
  }

  loadAllData() {
    this.payrollService.getEmployees().subscribe({
      next: res => { if (res.data) this.employees.set(res.data); }
    });
    this.payrollService.getPayrollRuns().subscribe({
      next: res => { if (res.data) this.payrollRuns.set(res.data); }
    });
    this.payrollService.getPendingStatutoryReturns().subscribe({
      next: res => { if (res.data) this.pendingReturns.set(res.data); }
    });
  }

  activeEmployeeCount = () => this.employees().filter(e => e.status === EmploymentStatus.Active).length;
  latestRun = () => this.payrollRuns().length > 0 ? this.payrollRuns()[0] : null;

  filteredEmployees() {
    if (!this.employeeSearch) return this.employees();
    const q = this.employeeSearch.toLowerCase();
    return this.employees().filter(e =>
      e.employeeCode.toLowerCase().includes(q) ||
      e.fullName.toLowerCase().includes(q) ||
      (e.department && e.department.toLowerCase().includes(q))
    );
  }

  createEmployee() {
    this.payrollService.createEmployee(this.newEmployee).subscribe({
      next: res => {
        if (res.success) {
          this.toast.success('Employee added successfully');
          this.showNewEmployeeModal = false;
          this.loadAllData();
        }
      },
      error: err => this.toast.error(err?.error?.message || 'Failed to create employee')
    });
  }

  terminateEmployee(emp: EmployeeDto) {
    if (!confirm(`Are you sure you want to terminate ${emp.fullName}?`)) return;
    const today = new Date().toISOString().split('T')[0];
    this.payrollService.terminateEmployee(emp.id, today, 'Resignation').subscribe({
      next: () => {
        this.toast.success('Employee status updated');
        this.loadAllData();
      }
    });
  }

  submitAttendance() {
    this.payrollService.markAttendance(this.quickAttendance).subscribe({
      next: () => {
        this.toast.success('Attendance saved');
      }
    });
  }

  finalizeAttendance() {
    this.payrollService.finalizeMonthlyAttendance(this.finalizeEmployeeId, this.finalizeYear, this.finalizeMonth).subscribe({
      next: res => {
        if (res.data) {
          this.toast.success(`Finalized! Paid days: ${res.data.paidDays}`);
        }
      }
    });
  }

  initiatePayrollRun() {
    this.payrollService.initiatePayrollRun(this.newRun).subscribe({
      next: res => {
        this.toast.success('Payroll run initiated');
        this.showNewRunModal = false;
        this.loadAllData();
      },
      error: err => this.toast.error(err?.error?.message || 'Payroll run failed')
    });
  }

  approveRun(runId: string) {
    this.payrollService.approvePayrollRun(runId).subscribe({
      next: () => {
        this.toast.success('Payroll run approved');
        this.loadAllData();
      }
    });
  }

  markPaid(runId: string) {
    this.payrollService.markPayrollPaid(runId).subscribe({
      next: () => {
        this.toast.success('Payroll marked as paid');
        this.loadAllData();
      }
    });
  }

  viewPayslips(runId: string) {
    this.payrollService.getPayslips(runId).subscribe({
      next: res => {
        if (res.data) this.selectedRunPayslips.set(res.data);
      }
    });
  }

  fileReturn(ret: StatutoryReturn) {
    const challan = prompt('Enter Challan/Reference number:');
    if (!challan) return;
    this.payrollService.fileStatutoryReturn(ret.id, challan, challan).subscribe({
      next: () => {
        this.toast.success('Challan recorded');
        this.loadAllData();
      }
    });
  }

  getEmploymentTypeName(type: number): string {
    const names = ['Permanent', 'Contract', 'Probation', 'Apprentice', 'Intern'];
    return names[type] || 'Unknown';
  }

  getStatusName(status: number): string {
    const names = ['Active', 'Resigned', 'Terminated', 'Retired', 'On Leave'];
    return names[status] || 'Unknown';
  }

  getRunStatusName(status: number): string {
    const names = ['Draft', 'Processing', 'Approved', 'Paid', 'Reversed'];
    return names[status] || 'Unknown';
  }

  getRunStatusBadge(status: number): string {
    switch (status) {
      case 1: return 'badge-warning';
      case 2: return 'badge-info';
      case 3: return 'badge-success';
      case 4: return 'badge-danger';
      default: return 'badge-secondary';
    }
  }

  getReturnTypeBadge(type: number): string {
    const names = ['Provident Fund (EPF)', 'ESI', 'Professional Tax', 'TDS Return'];
    return names[type] || 'Return';
  }
}
