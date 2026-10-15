import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ServicesService } from '../../core/services/services.service';
import { MasterDataService } from '../../core/services/master-data.service';
import { ToastService } from '../../core/services/toast.service';
import {
  Project,
  ProjectType,
  ProjectStatus,
  MilestoneStatus,
  CreateProjectRequest,
  CreateMilestoneRequest,
  ProjectProfitability
} from '../../core/models/services.models';
import { Party } from '../../core/models/master-data.models';

@Component({
  selector: 'app-project-portfolio',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="services-container">
      <!-- HEADER -->
      <header class="page-header">
        <div class="header-left">
          <div class="title-with-badge">
            <span class="module-icon">💼</span>
            <div>
              <h1 class="page-title">Project Portfolio & Engagements</h1>
              <p class="page-subtitle">Track client projects, milestone deliverables, burn rates, and financial margins</p>
            </div>
          </div>
        </div>

        <div class="header-actions">
          <button class="btn btn-secondary" (click)="loadProjects()">
            <span class="icon">🔄</span> Refresh
          </button>
          <button class="btn btn-primary" (click)="openCreateModal()">
            <span class="icon">➕</span> New Project
          </button>
        </div>
      </header>

      <!-- METRIC CARDS -->
      <div class="stats-row">
        <div class="stat-card">
          <span class="stat-label">Active Engagements</span>
          <span class="stat-value">{{ getCountByStatus(ProjectStatus.Active) }}</span>
          <span class="stat-desc">Ongoing client deliverables</span>
        </div>
        <div class="stat-card stat-info">
          <span class="stat-label">Total Portfolio</span>
          <span class="stat-value">{{ projects().length }}</span>
          <span class="stat-desc">All contracted projects</span>
        </div>
        <div class="stat-card stat-success">
          <span class="stat-label">Total Revenue</span>
          <span class="stat-value">\${{ getTotalPortfolioRevenue() | number:'1.2-2' }}</span>
          <span class="stat-desc">Recognized & unbilled</span>
        </div>
        <div class="stat-card stat-primary">
          <span class="stat-label">Average Margin</span>
          <span class="stat-value">{{ getAverageMargin() | number:'1.1-1' }}%</span>
          <span class="stat-desc">Blended profitability</span>
        </div>
      </div>

      <!-- FILTER BAR -->
      <div class="filter-bar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="input-search"
            placeholder="Search by project code, client, engagement name..."
            [(ngModel)]="searchQuery" />
        </div>

        <div class="filter-status">
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === null"
            (click)="selectedStatusFilter = null">
            All ({{ projects().length }})
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProjectStatus.Active"
            (click)="selectedStatusFilter = ProjectStatus.Active">
            Active
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProjectStatus.Planning"
            (click)="selectedStatusFilter = ProjectStatus.Planning">
            Planning
          </button>
          <button
            class="filter-pill"
            [class.active]="selectedStatusFilter === ProjectStatus.Completed"
            (click)="selectedStatusFilter = ProjectStatus.Completed">
            Completed
          </button>
        </div>
      </div>

      <!-- PROJECT CARDS -->
      <div class="project-grid" *ngIf="filteredProjects().length > 0; else noProjects">
        <div class="project-card" *ngFor="let p of filteredProjects()">
          <div class="card-top">
            <div>
              <span class="project-code">{{ p.projectCode }}</span>
              <h3 class="project-title">{{ p.name }}</h3>
              <span class="client-name">🏢 {{ p.clientName }}</span>
            </div>
            <div class="badge-col">
              <span [class]="'badge ' + getStatusClass(p.status)">
                {{ getStatusLabel(p.status) }}
              </span>
              <span class="type-tag">{{ getTypeLabel(p.type) }}</span>
            </div>
          </div>

          <p class="project-desc" *ngIf="p.description">{{ p.description }}</p>

          <!-- BUDGET & HOURS BURN -->
          <div class="burn-section">
            <div class="burn-label-row">
              <span>Hours Burn: {{ p.totalLoggedHours }} / {{ p.budgetHours > 0 ? p.budgetHours : '∞' }} hrs</span>
              <span class="burn-pct" *ngIf="p.budgetHours > 0">
                {{ (p.totalLoggedHours / p.budgetHours) * 100 | number:'1.0-0' }}%
              </span>
            </div>
            <div class="progress-bar-bg" *ngIf="p.budgetHours > 0">
              <div
                class="progress-bar-fill"
                [style.width.%]="Math.min(100, (p.totalLoggedHours / p.budgetHours) * 100)"
                [class.burn-warning]="(p.totalLoggedHours / p.budgetHours) > 0.8"
                [class.burn-danger]="(p.totalLoggedHours / p.budgetHours) >= 1.0"></div>
            </div>
          </div>

          <!-- FINANCIAL KPI ROW -->
          <div class="financial-row">
            <div class="fin-box">
              <span class="fin-label">Cost</span>
              <span class="fin-val text-muted">\${{ p.totalCost | number:'1.0-0' }}</span>
            </div>
            <div class="fin-box">
              <span class="fin-label">Revenue</span>
              <span class="fin-val text-success">\${{ p.totalRevenue | number:'1.0-0' }}</span>
            </div>
            <div class="fin-box">
              <span class="fin-label">Margin</span>
              <span class="fin-val bold" [class.text-success]="p.profitMarginPercent >= 30" [class.text-danger]="p.profitMarginPercent < 15">
                {{ p.profitMarginPercent | number:'1.1-1' }}%
              </span>
            </div>
          </div>

          <!-- MILESTONES SUMMARY -->
          <div class="milestones-preview" *ngIf="p.milestones.length > 0">
            <div class="ms-header">
              <span>Milestones ({{ p.milestones.length }})</span>
              <button class="btn-link" (click)="openMilestoneModal(p)">+ Add Milestone</button>
            </div>
            <div class="ms-chips">
              <span
                *ngFor="let m of p.milestones"
                class="ms-chip"
                [class.ms-completed]="m.status === MilestoneStatus.Completed || m.status === MilestoneStatus.Billed">
                {{ m.title }} (\${{ m.milestoneAmount | number:'1.0-0' }})
              </span>
            </div>
          </div>

          <!-- CARD ACTIONS -->
          <div class="card-actions">
            <button
              *ngIf="p.status === ProjectStatus.Planning"
              class="btn btn-sm btn-success"
              (click)="updateStatus(p.id, ProjectStatus.Active)">
              ▶ Start Project
            </button>
            <button
              *ngIf="p.status === ProjectStatus.Active"
              class="btn btn-sm btn-outline"
              (click)="updateStatus(p.id, ProjectStatus.Completed)">
              ✓ Complete
            </button>
            <button
              class="btn btn-sm btn-secondary"
              (click)="openMilestoneModal(p)">
              🎯 Milestones
            </button>
            <button
              class="btn btn-sm btn-primary"
              (click)="openProfitabilityModal(p.id)">
              📊 Profitability
            </button>
          </div>
        </div>
      </div>

      <ng-template #noProjects>
        <div class="empty-state">
          <span class="empty-icon">📁</span>
          <h3>No Projects Found</h3>
          <p>Create a Time & Materials or Fixed-Price client project to begin logging timesheets and tracking profitability.</p>
          <button class="btn btn-primary" (click)="openCreateModal()">➕ Create Project</button>
        </div>
      </ng-template>

      <!-- CREATE PROJECT MODAL -->
      <div class="modal-backdrop" *ngIf="showCreateModal">
        <div class="modal-card">
          <div class="modal-header">
            <h3>💼 Create New Client Project</h3>
            <button class="btn-close" (click)="closeCreateModal()">✕</button>
          </div>

          <div class="modal-body">
            <div class="form-grid">
              <div class="form-group col-span-2">
                <label>Client *</label>
                <select class="form-control" [(ngModel)]="newProject.clientId" (change)="onClientChange()">
                  <option value="">-- Select Client Organization --</option>
                  <option *ngFor="let c of clients()" [value]="c.id">
                    {{ c.name }} ({{ c.code }})
                  </option>
                </select>
              </div>

              <div class="form-group">
                <label>Project Code *</label>
                <input
                  type="text"
                  class="form-control"
                  placeholder="e.g. PRJ-ACME-01"
                  [(ngModel)]="newProject.projectCode" />
              </div>

              <div class="form-group">
                <label>Project Name *</label>
                <input
                  type="text"
                  class="form-control"
                  placeholder="e.g. Cloud Architecture Modernization"
                  [(ngModel)]="newProject.name" />
              </div>

              <div class="form-group">
                <label>Engagement Type *</label>
                <select class="form-control" [(ngModel)]="newProject.type">
                  <option [ngValue]="ProjectType.TimeAndMaterials">Time & Materials (Hourly)</option>
                  <option [ngValue]="ProjectType.FixedPrice">Fixed Price (Milestones)</option>
                  <option [ngValue]="ProjectType.Retainer">Retainer (Monthly SLA)</option>
                </select>
              </div>

              <div class="form-group">
                <label>Start Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newProject.startDate" />
              </div>

              <div class="form-group">
                <label>Budget Hours</label>
                <input type="number" min="0" step="10" class="form-control" [(ngModel)]="newProject.budgetHours" />
              </div>

              <div class="form-group">
                <label>Budget Amount ($)</label>
                <input type="number" min="0" step="500" class="form-control" [(ngModel)]="newProject.budgetAmount" />
              </div>

              <div class="form-group">
                <label>Default Hourly Bill Rate ($)</label>
                <input type="number" min="0" step="10" class="form-control" [(ngModel)]="newProject.defaultHourlyRate" />
              </div>

              <div class="form-group">
                <label>Default Hourly Cost Rate ($)</label>
                <input type="number" min="0" step="10" class="form-control" [(ngModel)]="newProject.defaultCostRate" />
              </div>

              <div class="form-group col-span-2">
                <label>Description / Deliverables</label>
                <textarea
                  class="form-control"
                  rows="2"
                  placeholder="Scope of work and client objectives..."
                  [(ngModel)]="newProject.description"></textarea>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeCreateModal()">Cancel</button>
            <button
              class="btn btn-primary"
              (click)="saveProject()"
              [disabled]="isSaving || !isProjectValid()">
              <span *ngIf="isSaving">Saving...</span>
              <span *ngIf="!isSaving">Save Project</span>
            </button>
          </div>
        </div>
      </div>

      <!-- ADD MILESTONE MODAL -->
      <div class="modal-backdrop" *ngIf="showMilestoneModal && activeProjectForMilestone">
        <div class="modal-card">
          <div class="modal-header">
            <div>
              <h3>🎯 Project Milestones</h3>
              <p class="modal-sub">{{ activeProjectForMilestone.projectCode }} - {{ activeProjectForMilestone.name }}</p>
            </div>
            <button class="btn-close" (click)="closeMilestoneModal()">✕</button>
          </div>

          <div class="modal-body">
            <div class="existing-milestones" *ngIf="activeProjectForMilestone.milestones.length > 0">
              <h4>Current Milestones</h4>
              <div class="ms-list">
                <div class="ms-item" *ngFor="let m of activeProjectForMilestone.milestones">
                  <div>
                    <span class="bold">{{ m.title }}</span>
                    <span class="sub-text">Due: {{ m.dueDate | date:'MMM d, y' }}</span>
                  </div>
                  <div class="ms-item-right">
                    <span class="bold">\${{ m.milestoneAmount | number:'1.2-2' }}</span>
                    <span class="badge" [class.badge-success]="m.status === MilestoneStatus.Completed || m.status === MilestoneStatus.Billed">
                      {{ getMilestoneStatusLabel(m.status) }}
                    </span>
                  </div>
                </div>
              </div>
            </div>

            <div class="form-grid mt-3">
              <div class="form-group col-span-2">
                <label>Milestone Title *</label>
                <input type="text" class="form-control" placeholder="e.g. Phase 1 Architecture Sign-off" [(ngModel)]="newMilestone.title" />
              </div>

              <div class="form-group">
                <label>Amount ($) *</label>
                <input type="number" min="0" step="100" class="form-control" [(ngModel)]="newMilestone.milestoneAmount" />
              </div>

              <div class="form-group">
                <label>Due Date *</label>
                <input type="date" class="form-control" [(ngModel)]="newMilestone.dueDate" />
              </div>

              <div class="form-group col-span-2">
                <label>Notes</label>
                <input type="text" class="form-control" placeholder="Acceptance criteria..." [(ngModel)]="newMilestone.description" />
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeMilestoneModal()">Close</button>
            <button
              class="btn btn-primary"
              (click)="saveMilestone()"
              [disabled]="isSaving || !newMilestone.title.trim() || newMilestone.milestoneAmount < 0">
              ➕ Add Milestone
            </button>
          </div>
        </div>
      </div>

      <!-- PROFITABILITY MODAL -->
      <div class="modal-backdrop" *ngIf="showProfitabilityModal && activeProfitability">
        <div class="modal-card modal-lg">
          <div class="modal-header">
            <div>
              <h3>📊 Project Financial Health & Margin Analysis</h3>
              <p class="modal-sub">{{ activeProfitability.projectCode }} - {{ activeProfitability.name }} ({{ activeProfitability.clientName }})</p>
            </div>
            <button class="btn-close" (click)="closeProfitabilityModal()">✕</button>
          </div>

          <div class="modal-body">
            <div class="kpi-grid">
              <div class="kpi-card">
                <span class="kpi-label">Logged Hours</span>
                <span class="kpi-value">{{ activeProfitability.actualHours }} hrs</span>
                <span class="kpi-sub">{{ activeProfitability.billableHours }} billable</span>
              </div>
              <div class="kpi-card">
                <span class="kpi-label">Total Cost</span>
                <span class="kpi-value">\${{ activeProfitability.totalCost | number:'1.2-2' }}</span>
                <span class="kpi-sub">Labor: \${{ activeProfitability.laborCost | number:'1.0-0' }} | Exp: \${{ activeProfitability.expenseCost | number:'1.0-0' }}</span>
              </div>
              <div class="kpi-card highlight">
                <span class="kpi-label">Total Revenue</span>
                <span class="kpi-value">\${{ activeProfitability.totalRevenue | number:'1.2-2' }}</span>
                <span class="kpi-sub">T&M: \${{ activeProfitability.laborRevenue | number:'1.0-0' }} | MS: \${{ activeProfitability.milestoneRevenue | number:'1.0-0' }}</span>
              </div>
              <div class="kpi-card primary">
                <span class="kpi-label">Net Profit</span>
                <span class="kpi-value" [class.text-success]="activeProfitability.netProfit >= 0" [class.text-danger]="activeProfitability.netProfit < 0">
                  \${{ activeProfitability.netProfit | number:'1.2-2' }}
                </span>
                <span class="kpi-sub">Margin: {{ activeProfitability.marginPercent | number:'1.1-1' }}%</span>
              </div>
            </div>
          </div>

          <div class="modal-footer">
            <button class="btn btn-secondary" (click)="closeProfitabilityModal()">Close</button>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .services-container {
      padding: 24px;
      max-width: 1400px;
      margin: 0 auto;
      font-family: inherit;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 24px;
    }

    .title-with-badge {
      display: flex;
      align-items: center;
      gap: 16px;
    }

    .module-icon {
      font-size: 32px;
      background: rgba(79, 70, 229, 0.1);
      border-radius: 12px;
      padding: 10px;
    }

    .page-title {
      font-size: 24px;
      font-weight: 700;
      color: #0f172a;
      margin: 0;
    }

    .page-subtitle {
      font-size: 14px;
      color: #64748b;
      margin: 4px 0 0 0;
    }

    .header-actions {
      display: flex;
      gap: 12px;
    }

    /* Stats Grid */
    .stats-row {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 16px;
      margin-bottom: 24px;
    }

    .stat-card {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 12px;
      padding: 16px 20px;
      display: flex;
      flex-direction: column;
      box-shadow: 0 1px 3px rgba(0,0,0,0.05);
    }

    .stat-label { font-size: 13px; font-weight: 500; color: #64748b; }
    .stat-value { font-size: 26px; font-weight: 700; color: #0f172a; margin: 6px 0; }
    .stat-desc { font-size: 12px; color: #94a3b8; }
    .stat-info .stat-value { color: #3b82f6; }
    .stat-success .stat-value { color: #10b981; }
    .stat-primary .stat-value { color: #6366f1; }

    /* Filters */
    .filter-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 20px;
      gap: 16px;
      flex-wrap: wrap;
    }

    .search-box {
      position: relative;
      flex: 1;
      max-width: 450px;
    }

    .search-icon {
      position: absolute;
      left: 12px;
      top: 50%;
      transform: translateY(-50%);
      font-size: 14px;
      color: #94a3b8;
    }

    .input-search {
      width: 100%;
      padding: 10px 12px 10px 36px;
      border: 1px solid #cbd5e1;
      border-radius: 8px;
      font-size: 14px;
      outline: none;
    }

    .filter-status { display: flex; gap: 8px; }

    .filter-pill {
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 20px;
      padding: 6px 14px;
      font-size: 13px;
      cursor: pointer;
      color: #64748b;
      font-weight: 500;
      transition: all 0.2s ease;
    }

    .filter-pill.active {
      background: #4f46e5;
      color: #ffffff;
      border-color: #4f46e5;
    }

    /* Project Cards */
    .project-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(380px, 1fr));
      gap: 20px;
    }

    .project-card {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 12px;
      padding: 20px;
      display: flex;
      flex-direction: column;
      box-shadow: 0 1px 3px rgba(0,0,0,0.05);
      transition: box-shadow 0.2s ease;
    }

    .project-card:hover {
      box-shadow: 0 4px 12px rgba(0,0,0,0.08);
    }

    .card-top {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      margin-bottom: 12px;
    }

    .project-code {
      font-size: 11px;
      font-weight: 700;
      color: #6366f1;
      text-transform: uppercase;
      letter-spacing: 0.5px;
    }

    .project-title {
      font-size: 16px;
      font-weight: 700;
      color: #0f172a;
      margin: 2px 0 4px 0;
    }

    .client-name {
      font-size: 13px;
      color: #64748b;
    }

    .badge-col {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
      gap: 4px;
    }

    .badge {
      padding: 3px 8px;
      border-radius: 10px;
      font-size: 11px;
      font-weight: 600;
    }

    .badge-draft { background: #fef3c7; color: #b45309; }
    .badge-active { background: #dcfce7; color: #15803d; }
    .badge-hold { background: #fee2e2; color: #b91c1c; }
    .badge-completed { background: #e0f2fe; color: #0369a1; }

    .type-tag {
      font-size: 11px;
      color: #475569;
      background: #f1f5f9;
      padding: 2px 6px;
      border-radius: 4px;
    }

    .project-desc {
      font-size: 13px;
      color: #475569;
      line-height: 1.4;
      margin-bottom: 14px;
    }

    /* Burn Section */
    .burn-section {
      background: #f8fafc;
      padding: 10px 12px;
      border-radius: 8px;
      margin-bottom: 12px;
    }

    .burn-label-row {
      display: flex;
      justify-content: space-between;
      font-size: 12px;
      color: #64748b;
      font-weight: 500;
      margin-bottom: 6px;
    }

    .progress-bar-bg {
      height: 6px;
      background: #e2e8f0;
      border-radius: 3px;
      overflow: hidden;
    }

    .progress-bar-fill {
      height: 100%;
      background: #4f46e5;
      border-radius: 3px;
      transition: width 0.3s;
    }

    .burn-warning { background: #f59e0b; }
    .burn-danger { background: #ef4444; }

    /* Financial Row */
    .financial-row {
      display: flex;
      justify-content: space-between;
      background: #f1f5f9;
      padding: 8px 14px;
      border-radius: 6px;
      margin-bottom: 12px;
    }

    .fin-box {
      display: flex;
      flex-direction: column;
    }

    .fin-label { font-size: 10px; text-transform: uppercase; color: #64748b; font-weight: 600; }
    .fin-val { font-size: 14px; font-weight: 600; margin-top: 2px; }

    /* Milestones */
    .milestones-preview {
      margin-bottom: 14px;
    }

    .ms-header {
      display: flex;
      justify-content: space-between;
      font-size: 12px;
      font-weight: 600;
      color: #475569;
      margin-bottom: 6px;
    }

    .btn-link {
      background: none;
      border: none;
      color: #4f46e5;
      font-size: 11px;
      font-weight: 600;
      cursor: pointer;
      padding: 0;
    }

    .ms-chips {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
    }

    .ms-chip {
      font-size: 11px;
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      padding: 2px 8px;
      border-radius: 12px;
      color: #64748b;
    }

    .ms-completed {
      background: #dcfce7;
      border-color: #86efac;
      color: #15803d;
      font-weight: 600;
    }

    .card-actions {
      display: flex;
      gap: 8px;
      margin-top: auto;
      padding-top: 12px;
      border-top: 1px solid #f1f5f9;
      flex-wrap: wrap;
    }

    /* Buttons */
    .btn {
      padding: 8px 16px;
      border-radius: 8px;
      font-size: 14px;
      font-weight: 500;
      border: none;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      transition: all 0.2s;
    }

    .btn-sm { padding: 5px 10px; font-size: 12px; }
    .btn-primary { background: #4f46e5; color: #ffffff; }
    .btn-primary:hover { background: #4338ca; }
    .btn-secondary { background: #f1f5f9; color: #334155; }
    .btn-secondary:hover { background: #e2e8f0; }
    .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #475569; }
    .btn-outline:hover { background: #f8fafc; }
    .btn-success { background: #10b981; color: #ffffff; }
    .btn-success:hover { background: #059669; }

    /* Modals */
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.6);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 20px;
    }

    .modal-card {
      background: #ffffff;
      border-radius: 14px;
      width: 100%;
      max-width: 600px;
      max-height: 90vh;
      display: flex;
      flex-direction: column;
      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.2);
    }

    .modal-lg { max-width: 750px; }

    .modal-header {
      padding: 16px 24px;
      border-bottom: 1px solid #e2e8f0;
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
    }

    .modal-sub { font-size: 13px; color: #64748b; margin: 4px 0 0 0; }
    .btn-close { background: none; border: none; font-size: 18px; cursor: pointer; color: #94a3b8; }
    .modal-body { padding: 20px 24px; overflow-y: auto; }
    .modal-footer { padding: 16px 24px; border-top: 1px solid #e2e8f0; display: flex; justify-content: flex-end; gap: 12px; }

    .form-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 14px; }
    .col-span-2 { grid-column: span 2; }
    .form-group { display: flex; flex-direction: column; gap: 4px; }
    .form-group label { font-size: 12px; font-weight: 600; color: #475569; }
    .form-control { padding: 8px 12px; border: 1px solid #cbd5e1; border-radius: 6px; font-size: 13px; outline: none; }

    .existing-milestones { background: #f8fafc; border-radius: 8px; padding: 12px; margin-bottom: 16px; }
    .existing-milestones h4 { font-size: 13px; font-weight: 600; margin: 0 0 8px 0; color: #334155; }
    .ms-list { display: flex; flex-direction: column; gap: 6px; }
    .ms-item { display: flex; justify-content: space-between; align-items: center; padding: 6px 10px; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 6px; font-size: 12px; }
    .ms-item-right { display: flex; align-items: center; gap: 8px; }

    /* KPI Grid */
    .kpi-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 12px; }
    .kpi-card { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 16px; display: flex; flex-direction: column; }
    .kpi-label { font-size: 11px; text-transform: uppercase; font-weight: 600; color: #64748b; }
    .kpi-value { font-size: 22px; font-weight: 700; color: #0f172a; margin: 6px 0; }
    .kpi-sub { font-size: 12px; color: #94a3b8; }
    .kpi-card.highlight { background: #eef2ff; border-color: #c7d2fe; }
    .kpi-card.highlight .kpi-value { color: #4338ca; }
    .kpi-card.primary { background: #ecfdf5; border-color: #a7f3d0; }
    .kpi-card.primary .kpi-value { color: #059669; }

    .empty-state { text-align: center; padding: 60px 20px; background: #ffffff; border: 1px dashed #cbd5e1; border-radius: 12px; }
    .empty-icon { font-size: 48px; display: block; margin-bottom: 12px; }
    .bold { font-weight: 600; }
    .sub-text { font-size: 11px; color: #94a3b8; display: block; }
    .text-success { color: #10b981; }
    .text-danger { color: #ef4444; }
    .text-muted { color: #64748b; }
    .mt-3 { margin-top: 16px; }
  `]
})
export class ProjectPortfolioComponent implements OnInit {
  private readonly servicesService = inject(ServicesService);
  private readonly masterDataService = inject(MasterDataService);
  private readonly toast = inject(ToastService);

  readonly Math = Math;
  readonly ProjectType = ProjectType;
  readonly ProjectStatus = ProjectStatus;
  readonly MilestoneStatus = MilestoneStatus;

  projects = signal<Project[]>([]);
  clients = signal<Party[]>([]);

  searchQuery = '';
  selectedStatusFilter: ProjectStatus | null = null;

  showCreateModal = false;
  isSaving = false;
  newProject: {
    projectCode: string;
    name: string;
    clientId: string;
    clientName: string;
    type: ProjectType;
    startDate: string;
    budgetHours: number;
    budgetAmount: number;
    defaultHourlyRate: number;
    defaultCostRate: number;
    description: string;
  } = {
    projectCode: `PRJ-${new Date().getFullYear()}-${Math.floor(100 + Math.random() * 900)}`,
    name: '',
    clientId: '',
    clientName: '',
    type: ProjectType.TimeAndMaterials,
    startDate: new Date().toISOString().substring(0, 10),
    budgetHours: 100,
    budgetAmount: 15000,
    defaultHourlyRate: 150,
    defaultCostRate: 75,
    description: ''
  };

  showMilestoneModal = false;
  activeProjectForMilestone: Project | null = null;
  newMilestone: {
    title: string;
    milestoneAmount: number;
    dueDate: string;
    description: string;
  } = {
    title: '',
    milestoneAmount: 5000,
    dueDate: new Date(Date.now() + 30 * 86400000).toISOString().substring(0, 10),
    description: ''
  };

  showProfitabilityModal = false;
  activeProfitability: ProjectProfitability | null = null;

  ngOnInit(): void {
    this.loadProjects();
    this.loadClients();
  }

  loadProjects(): void {
    this.servicesService.getProjects().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.projects.set(res.data);
        }
      },
      error: () => this.toast.showError('Failed to load project portfolio.')
    });
  }

  loadClients(): void {
    this.masterDataService.getParties().subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.clients.set(res.data);
        }
      }
    });
  }

  filteredProjects(): Project[] {
    return this.projects().filter(p => {
      const matchesSearch = !this.searchQuery ||
        p.projectCode.toLowerCase().includes(this.searchQuery.toLowerCase()) ||
        p.name.toLowerCase().includes(this.searchQuery.toLowerCase()) ||
        p.clientName.toLowerCase().includes(this.searchQuery.toLowerCase());

      const matchesStatus = this.selectedStatusFilter === null || p.status === this.selectedStatusFilter;
      return matchesSearch && matchesStatus;
    });
  }

  getCountByStatus(status: ProjectStatus): number {
    return this.projects().filter(p => p.status === status).length;
  }

  getTotalPortfolioRevenue(): number {
    return this.projects().reduce((sum, p) => sum + p.totalRevenue, 0);
  }

  getAverageMargin(): number {
    const list = this.projects().filter(p => p.totalRevenue > 0);
    if (list.length === 0) return 0;
    return list.reduce((sum, p) => sum + p.profitMarginPercent, 0) / list.length;
  }

  getStatusClass(status: ProjectStatus): string {
    switch (status) {
      case ProjectStatus.Planning: return 'badge-draft';
      case ProjectStatus.Active: return 'badge-active';
      case ProjectStatus.OnHold: return 'badge-hold';
      case ProjectStatus.Completed: return 'badge-completed';
      default: return '';
    }
  }

  getStatusLabel(status: ProjectStatus): string {
    switch (status) {
      case ProjectStatus.Planning: return 'Planning';
      case ProjectStatus.Active: return 'Active';
      case ProjectStatus.OnHold: return 'On Hold';
      case ProjectStatus.Completed: return 'Completed';
      case ProjectStatus.Cancelled: return 'Cancelled';
      default: return 'Unknown';
    }
  }

  getTypeLabel(type: ProjectType): string {
    switch (type) {
      case ProjectType.TimeAndMaterials: return 'Time & Materials';
      case ProjectType.FixedPrice: return 'Fixed Price';
      case ProjectType.Retainer: return 'Retainer SLA';
      default: return 'Standard';
    }
  }

  getMilestoneStatusLabel(status: MilestoneStatus): string {
    switch (status) {
      case MilestoneStatus.Pending: return 'Pending';
      case MilestoneStatus.InProgress: return 'In Progress';
      case MilestoneStatus.Completed: return 'Completed';
      case MilestoneStatus.Billed: return 'Billed';
      default: return 'Open';
    }
  }

  onClientChange(): void {
    const client = this.clients().find(c => c.id === this.newProject.clientId);
    if (client) {
      this.newProject.clientName = client.name;
    }
  }

  openCreateModal(): void {
    this.newProject = {
      projectCode: `PRJ-${new Date().getFullYear()}-${Math.floor(100 + Math.random() * 900)}`,
      name: '',
      clientId: this.clients().length > 0 ? this.clients()[0].id : '',
      clientName: this.clients().length > 0 ? this.clients()[0].name : '',
      type: ProjectType.TimeAndMaterials,
      startDate: new Date().toISOString().substring(0, 10),
      budgetHours: 100,
      budgetAmount: 15000,
      defaultHourlyRate: 150,
      defaultCostRate: 75,
      description: ''
    };
    this.showCreateModal = true;
  }

  closeCreateModal(): void {
    this.showCreateModal = false;
  }

  isProjectValid(): boolean {
    return (
      !!this.newProject.projectCode.trim() &&
      !!this.newProject.name.trim() &&
      !!this.newProject.clientId &&
      !!this.newProject.startDate
    );
  }

  saveProject(): void {
    if (!this.isProjectValid()) return;

    this.isSaving = true;
    const request: CreateProjectRequest = {
      projectCode: this.newProject.projectCode.trim(),
      name: this.newProject.name.trim(),
      clientId: this.newProject.clientId,
      clientName: this.newProject.clientName || 'Client',
      type: this.newProject.type,
      startDate: new Date(this.newProject.startDate).toISOString(),
      budgetHours: Number(this.newProject.budgetHours) || 0,
      budgetAmount: Number(this.newProject.budgetAmount) || 0,
      defaultHourlyRate: Number(this.newProject.defaultHourlyRate) || 0,
      defaultCostRate: Number(this.newProject.defaultCostRate) || 0,
      description: this.newProject.description?.trim() || undefined
    };

    this.servicesService.createProject(request).subscribe({
      next: (res) => {
        this.isSaving = false;
        if (res.success) {
          this.toast.showSuccess(`Project ${res.data?.projectCode} created!`);
          this.closeCreateModal();
          this.loadProjects();
        }
      },
      error: (err) => {
        this.isSaving = false;
        this.toast.showError(err.error?.message || 'Failed to create project.');
      }
    });
  }

  updateStatus(projectId: string, status: ProjectStatus): void {
    this.servicesService.updateProjectStatus(projectId, status).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Project status updated.');
          this.loadProjects();
        }
      },
      error: (err) => this.toast.showError(err.error?.message || 'Failed to update status.')
    });
  }

  openMilestoneModal(project: Project): void {
    this.activeProjectForMilestone = project;
    this.newMilestone = {
      title: '',
      milestoneAmount: 5000,
      dueDate: new Date(Date.now() + 30 * 86400000).toISOString().substring(0, 10),
      description: ''
    };
    this.showMilestoneModal = true;
  }

  closeMilestoneModal(): void {
    this.showMilestoneModal = false;
    this.activeProjectForMilestone = null;
  }

  saveMilestone(): void {
    if (!this.activeProjectForMilestone || !this.newMilestone.title.trim()) return;

    this.isSaving = true;
    const request: CreateMilestoneRequest = {
      title: this.newMilestone.title.trim(),
      milestoneAmount: Number(this.newMilestone.milestoneAmount) || 0,
      dueDate: new Date(this.newMilestone.dueDate).toISOString(),
      description: this.newMilestone.description?.trim() || undefined
    };

    this.servicesService.addMilestone(this.activeProjectForMilestone.id, request).subscribe({
      next: (res) => {
        this.isSaving = false;
        if (res.success) {
          this.toast.showSuccess('Milestone added successfully!');
          this.closeMilestoneModal();
          this.loadProjects();
        }
      },
      error: (err) => {
        this.isSaving = false;
        this.toast.showError(err.error?.message || 'Failed to add milestone.');
      }
    });
  }

  openProfitabilityModal(projectId: string): void {
    this.servicesService.getProfitability(projectId).subscribe({
      next: (res) => {
        if (res.success && res.data) {
          this.activeProfitability = res.data;
          this.showProfitabilityModal = true;
        }
      },
      error: (err) => this.toast.showError(err.error?.message || 'Failed to calculate profitability.')
    });
  }

  closeProfitabilityModal(): void {
    this.showProfitabilityModal = false;
    this.activeProfitability = null;
  }
}
