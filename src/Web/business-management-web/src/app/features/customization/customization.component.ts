import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  CustomizationService,
  CustomFieldDefinitionDto,
  CustomFieldType,
  LabelOverrideDto,
  DocumentTemplateDto,
  ApprovalRuleDto,
  ApprovalRequestDto,
  WorkflowTriggerCondition
} from '../../core/services/customization.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-customization',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="customization-container">
      <div class="page-header">
        <div class="header-titles">
          <h1 class="page-title">Platform Customization & Workflows</h1>
          <p class="page-subtitle">Configure dynamic custom attributes, terminology overrides, document layout templates, and safe rule-based approvals.</p>
        </div>
        <div class="header-actions">
          @if (activeTab() === 'fields') {
            <button class="btn btn-primary" (click)="openFieldModal()">
              <span>➕ Add Custom Field</span>
            </button>
          } @else if (activeTab() === 'labels') {
            <button class="btn btn-primary" (click)="openLabelModal()">
              <span>🏷️ Override Terminology</span>
            </button>
          } @else if (activeTab() === 'templates') {
            <button class="btn btn-primary" (click)="openTemplateModal()">
              <span>📄 New Document Template</span>
            </button>
          } @else if (activeTab() === 'workflow') {
            <button class="btn btn-primary" (click)="openRuleModal()">
              <span>⚡ New Approval Rule</span>
            </button>
          }
        </div>
      </div>

      <!-- Navigation Tabs -->
      <div class="nav-tabs">
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'fields'"
          (click)="setActiveTab('fields')">
          <span class="tab-icon">🏷️</span> Custom Fields
          <span class="badge">{{ customFields().length }}</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'labels'"
          (click)="setActiveTab('labels')">
          <span class="tab-icon">🌐</span> Terminology Overrides
          <span class="badge">{{ labelOverrides().length }}</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'templates'"
          (click)="setActiveTab('templates')">
          <span class="tab-icon">📑</span> Document Templates
          <span class="badge">{{ templates().length }}</span>
        </button>
        <button
          class="tab-btn"
          [class.active]="activeTab() === 'workflow'"
          (click)="setActiveTab('workflow')">
          <span class="tab-icon">⚖️</span> Approval Rules & Queue
          @if (pendingApprovals().length > 0) {
            <span class="badge badge-warning">{{ pendingApprovals().length }} Pending</span>
          }
        </button>
      </div>

      <!-- TAB 1: CUSTOM FIELDS -->
      @if (activeTab() === 'fields') {
        <div class="tab-content card">
          <div class="filter-bar">
            <div class="filter-group">
              <label for="entityFilter">Target Entity:</label>
              <select id="entityFilter" [(ngModel)]="selectedEntityType" (change)="loadCustomFields()">
                <option value="">All Entities</option>
                <option value="Customer">Customer</option>
                <option value="Supplier">Supplier</option>
                <option value="Product">Product</option>
                <option value="SalesOrder">Sales Order</option>
                <option value="SalesInvoice">Sales Invoice</option>
                <option value="PurchaseOrder">Purchase Order</option>
              </select>
            </div>
            <span class="hint-text">Max 20 custom fields per entity type. Safe, indexed key-value storage.</span>
          </div>

          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Entity</th>
                  <th>Field Name</th>
                  <th>Display Label</th>
                  <th>Type</th>
                  <th>Required</th>
                  <th>Sort Order</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (field of customFields(); track field.id) {
                  <tr>
                    <td><span class="entity-pill">{{ field.entityType }}</span></td>
                    <td class="font-mono">{{ field.fieldName }}</td>
                    <td><strong>{{ field.label }}</strong></td>
                    <td><span class="type-pill" [class]="field.fieldType.toLowerCase()">{{ field.fieldType }}</span></td>
                    <td>
                      @if (field.isRequired) {
                        <span class="badge badge-danger">Required</span>
                      } @else {
                        <span class="badge badge-neutral">Optional</span>
                      }
                    </td>
                    <td>{{ field.sortOrder }}</td>
                    <td>
                      @if (field.isActive) {
                        <span class="badge badge-success">Active</span>
                      } @else {
                        <span class="badge badge-muted">Inactive</span>
                      }
                    </td>
                    <td>
                      <button class="btn-icon text-danger" title="Delete Field" (click)="deleteCustomField(field)">🗑️</button>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="8" class="text-center py-8 text-muted">
                      No custom fields defined yet for this entity. Click "Add Custom Field" to create one.
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }

      <!-- TAB 2: TERMINOLOGY & LABELS -->
      @if (activeTab() === 'labels') {
        <div class="tab-content card">
          <div class="filter-bar">
            <span class="hint-text">Adapt vocabulary to your industry (e.g., "Client" instead of "Customer", "Challan" instead of "Delivery Note").</span>
          </div>

          <div class="table-responsive">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Category</th>
                  <th>Dictionary Key</th>
                  <th>System Default</th>
                  <th>Tenant Override</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (lbl of labelOverrides(); track lbl.id) {
                  <tr>
                    <td><span class="badge badge-neutral">{{ lbl.category }}</span></td>
                    <td class="font-mono">{{ lbl.key }}</td>
                    <td class="text-muted">{{ lbl.defaultValue }}</td>
                    <td><strong class="text-primary">{{ lbl.customValue }}</strong></td>
                    <td>
                      <button class="btn btn-sm btn-outline" (click)="resetLabel(lbl.key)">Reset to Default</button>
                    </td>
                  </tr>
                } @empty {
                  <tr>
                    <td colspan="5" class="text-center py-8 text-muted">
                      No terminology overrides configured yet. Click "Override Terminology" to tailor your business terms.
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }

      <!-- TAB 3: DOCUMENT TEMPLATES -->
      @if (activeTab() === 'templates') {
        <div class="tab-content card">
          <div class="template-grid">
            @for (tpl of templates(); track tpl.id) {
              <div class="template-card" [class.is-default]="tpl.isDefault">
                <div class="template-header">
                  <div>
                    <h3 class="template-title">{{ tpl.templateName }}</h3>
                    <span class="entity-pill">{{ tpl.documentType }}</span>
                  </div>
                  @if (tpl.isDefault) {
                    <span class="badge badge-success">DEFAULT</span>
                  }
                </div>
                <div class="template-body">
                  <div class="meta-row">
                    <span class="meta-label">Primary Color:</span>
                    <span class="color-preview" [style.backgroundColor]="tpl.primaryColorHex"></span>
                    <span>{{ tpl.primaryColorHex }}</span>
                  </div>
                  <div class="meta-row">
                    <span class="meta-label">Font Family:</span>
                    <span>{{ tpl.fontFamily }}</span>
                  </div>
                  <div class="meta-row">
                    <span class="meta-label">Show Logo:</span>
                    <span>{{ tpl.showLogo ? 'Yes' : 'No' }}</span>
                  </div>
                  @if (tpl.termsAndConditions) {
                    <div class="terms-preview">
                      <span class="meta-label">Terms:</span>
                      <p>{{ tpl.termsAndConditions }}</p>
                    </div>
                  }
                </div>
                <div class="template-footer">
                  <button class="btn btn-sm btn-outline text-danger" (click)="deleteTemplate(tpl)">Delete</button>
                </div>
              </div>
            } @empty {
              <div class="empty-state">
                <p>No custom document templates created yet. Default system templates are currently active.</p>
              </div>
            }
          </div>
        </div>
      }

      <!-- TAB 4: WORKFLOW RULES & APPROVAL QUEUE -->
      @if (activeTab() === 'workflow') {
        <div class="workflow-container">
          <!-- Pending Approval Queue -->
          <div class="card mb-6">
            <div class="card-header">
              <h2 class="card-title">Pending Approvals Queue</h2>
              <span class="badge badge-warning">{{ pendingApprovals().length }} Awaiting Action</span>
            </div>
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Entity Type</th>
                    <th>Document Ref</th>
                    <th>Trigger Reason</th>
                    <th>Required Role</th>
                    <th>Requested By</th>
                    <th>Date</th>
                    <th>Decision</th>
                  </tr>
                </thead>
                <tbody>
                  @for (req of pendingApprovals(); track req.id) {
                    <tr>
                      <td><span class="entity-pill">{{ req.entityType }}</span></td>
                      <td class="font-mono font-bold">{{ req.entityId.substring(0, 8) }}</td>
                      <td>
                        <strong>{{ req.ruleName }}</strong>
                        <div class="text-xs text-muted">Value: {{ req.triggerValue | currency:'INR':'symbol':'1.2-2' }}</div>
                      </td>
                      <td><span class="badge badge-primary">{{ req.requiredApproverRole }}</span></td>
                      <td>{{ req.requestedBy }}</td>
                      <td>{{ req.requestedAt | date:'short' }}</td>
                      <td class="actions-cell">
                        <button class="btn btn-sm btn-success" (click)="reviewApproval(req, true)">✓ Approve</button>
                        <button class="btn btn-sm btn-danger" (click)="reviewApproval(req, false)">✕ Reject</button>
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="7" class="text-center py-6 text-muted">
                        No transactions currently waiting for approval.
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </div>

          <!-- Configured Safe Approval Rules -->
          <div class="card">
            <div class="card-header">
              <h2 class="card-title">Configured Approval Rules (Rule 19 Compliant)</h2>
              <span class="hint-text">Condition evaluations are strictly parameter-driven; no arbitrary code execution.</span>
            </div>
            <div class="table-responsive">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Entity</th>
                    <th>Rule Name</th>
                    <th>Condition</th>
                    <th>Threshold</th>
                    <th>Approver Role</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  @for (rule of approvalRules(); track rule.id) {
                    <tr>
                      <td><span class="entity-pill">{{ rule.entityType }}</span></td>
                      <td><strong>{{ rule.ruleName }}</strong></td>
                      <td>
                        <span class="condition-pill">{{ formatCondition(rule.triggerCondition) }}</span>
                      </td>
                      <td class="font-bold">{{ rule.thresholdValue | number:'1.2-2' }}</td>
                      <td><span class="badge badge-primary">{{ rule.requiredApproverRole }}</span></td>
                      <td>
                        @if (rule.isActive) {
                          <span class="badge badge-success">Active</span>
                        } @else {
                          <span class="badge badge-muted">Inactive</span>
                        }
                      </td>
                      <td>
                        <button class="btn-icon text-danger" title="Delete Rule" (click)="deleteRule(rule)">🗑️</button>
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="7" class="text-center py-6 text-muted">
                        No approval rules defined yet.
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </div>
        </div>
      }

      <!-- MODAL: ADD CUSTOM FIELD -->
      @if (showFieldModal()) {
        <div class="modal-backdrop" (click)="closeModals()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>Add Custom Field</h2>
              <button class="close-btn" (click)="closeModals()">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-group">
                <label>Target Entity</label>
                <select [(ngModel)]="newField.entityType">
                  <option value="Customer">Customer</option>
                  <option value="Supplier">Supplier</option>
                  <option value="Product">Product</option>
                  <option value="SalesOrder">Sales Order</option>
                  <option value="SalesInvoice">Sales Invoice</option>
                  <option value="PurchaseOrder">Purchase Order</option>
                </select>
              </div>
              <div class="form-group">
                <label>Field Identifier (Letters and Numbers)</label>
                <input type="text" [(ngModel)]="newField.fieldName" placeholder="e.g. LoyaltyCode">
              </div>
              <div class="form-group">
                <label>User-Facing Label</label>
                <input type="text" [(ngModel)]="newField.label" placeholder="e.g. Loyalty Card Code">
              </div>
              <div class="form-group">
                <label>Field Type</label>
                <select [(ngModel)]="newField.fieldType">
                  <option value="Text">Text</option>
                  <option value="Number">Number</option>
                  <option value="Date">Date</option>
                  <option value="Boolean">Boolean (Yes/No)</option>
                  <option value="Select">Dropdown (Select)</option>
                </select>
              </div>
              <div class="form-checkbox">
                <input type="checkbox" id="chkRequired" [(ngModel)]="newField.isRequired">
                <label for="chkRequired">Mandatory Field</label>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-outline" (click)="closeModals()">Cancel</button>
              <button class="btn btn-primary" (click)="saveCustomField()">Save Field</button>
            </div>
          </div>
        </div>
      }

      <!-- MODAL: OVERRIDE TERMINOLOGY -->
      @if (showLabelModal()) {
        <div class="modal-backdrop" (click)="closeModals()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>Override Business Terminology</h2>
              <button class="close-btn" (click)="closeModals()">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-group">
                <label>Dictionary Key</label>
                <input type="text" [(ngModel)]="newLabel.key" placeholder="e.g. Party.Customer">
              </div>
              <div class="form-group">
                <label>System Default</label>
                <input type="text" [(ngModel)]="newLabel.defaultValue" placeholder="e.g. Customer">
              </div>
              <div class="form-group">
                <label>Your Preferred Term</label>
                <input type="text" [(ngModel)]="newLabel.customValue" placeholder="e.g. Client">
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-outline" (click)="closeModals()">Cancel</button>
              <button class="btn btn-primary" (click)="saveLabelOverride()">Save Override</button>
            </div>
          </div>
        </div>
      }

      <!-- MODAL: CREATE APPROVAL RULE -->
      @if (showRuleModal()) {
        <div class="modal-backdrop" (click)="closeModals()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>Create Approval Rule</h2>
              <button class="close-btn" (click)="closeModals()">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-group">
                <label>Target Entity</label>
                <select [(ngModel)]="newRule.entityType">
                  <option value="SalesOrder">Sales Order</option>
                  <option value="SalesInvoice">Sales Invoice</option>
                  <option value="PurchaseOrder">Purchase Order</option>
                </select>
              </div>
              <div class="form-group">
                <label>Rule Description</label>
                <input type="text" [(ngModel)]="newRule.ruleName" placeholder="e.g. High Value Order Approval">
              </div>
              <div class="form-group">
                <label>Trigger Condition</label>
                <select [(ngModel)]="newRule.triggerCondition">
                  <option value="AmountGreaterThan">Transaction Amount Exceeds Threshold</option>
                  <option value="DiscountPercentGreaterThan">Discount % Exceeds Threshold</option>
                  <option value="CreditLimitExceeded">Customer Credit Limit Exceeded</option>
                </select>
              </div>
              <div class="form-group">
                <label>Threshold Value</label>
                <input type="number" [(ngModel)]="newRule.thresholdValue" placeholder="e.g. 50000">
              </div>
              <div class="form-group">
                <label>Required Approver Role</label>
                <select [(ngModel)]="newRule.requiredApproverRole">
                  <option value="Manager">Manager</option>
                  <option value="SalesDirector">Sales Director</option>
                  <option value="FinanceManager">Finance Manager</option>
                  <option value="Admin">Administrator</option>
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-outline" (click)="closeModals()">Cancel</button>
              <button class="btn btn-primary" (click)="saveRule()">Create Rule</button>
            </div>
          </div>
        </div>
      }

      <!-- MODAL: CREATE TEMPLATE -->
      @if (showTemplateModal()) {
        <div class="modal-backdrop" (click)="closeModals()">
          <div class="modal-dialog" (click)="$event.stopPropagation()">
            <div class="modal-header">
              <h2>New Document Template</h2>
              <button class="close-btn" (click)="closeModals()">&times;</button>
            </div>
            <div class="modal-body">
              <div class="form-group">
                <label>Document Type</label>
                <select [(ngModel)]="newTemplate.documentType">
                  <option value="SalesInvoice">Sales Invoice (Tax Invoice)</option>
                  <option value="PurchaseOrder">Purchase Order</option>
                  <option value="DispatchChallan">Dispatch Challan</option>
                </select>
              </div>
              <div class="form-group">
                <label>Template Name</label>
                <input type="text" [(ngModel)]="newTemplate.templateName" placeholder="e.g. Modern Minimalist">
              </div>
              <div class="form-group">
                <label>Accent Brand Color</label>
                <input type="color" [(ngModel)]="newTemplate.primaryColorHex" class="color-picker-input">
              </div>
              <div class="form-group">
                <label>Terms & Conditions Note</label>
                <textarea rows="3" [(ngModel)]="newTemplate.termsAndConditions" placeholder="Payment due within 30 days..."></textarea>
              </div>
              <div class="form-checkbox">
                <input type="checkbox" id="chkDefault" [(ngModel)]="newTemplate.isDefault">
                <label for="chkDefault">Set as Default Template for this document type</label>
              </div>
            </div>
            <div class="modal-footer">
              <button class="btn btn-outline" (click)="closeModals()">Cancel</button>
              <button class="btn btn-primary" (click)="saveTemplate()">Create Template</button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .customization-container {
      padding: 24px;
      max-width: 1300px;
      margin: 0 auto;
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 16px;
    }

    .page-title {
      font-size: 1.75rem;
      font-weight: 700;
      color: var(--text-color, #f3f4f6);
      margin: 0 0 6px 0;
    }

    .page-subtitle {
      color: var(--text-dim, #9ca3af);
      font-size: 0.9375rem;
      margin: 0;
    }

    .nav-tabs {
      display: flex;
      gap: 8px;
      border-bottom: 1px solid var(--border-color, rgba(255, 255, 255, 0.1));
      padding-bottom: 8px;
    }

    .tab-btn {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 10px 16px;
      border-radius: 8px;
      border: none;
      background: transparent;
      color: var(--text-dim, #9ca3af);
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.2s ease;
    }

    .tab-btn:hover {
      background: rgba(255, 255, 255, 0.05);
      color: #fff;
    }

    .tab-btn.active {
      background: rgba(59, 130, 246, 0.15);
      color: #60a5fa;
      border: 1px solid rgba(59, 130, 246, 0.3);
    }

    .badge {
      font-size: 0.6875rem;
      font-weight: 700;
      padding: 2px 6px;
      border-radius: 999px;
    }

    .badge-primary { background: rgba(59, 130, 246, 0.2); color: #60a5fa; }
    .badge-warning { background: rgba(245, 158, 11, 0.2); color: #fbbf24; }
    .badge-success { background: rgba(16, 185, 129, 0.2); color: #34d399; }
    .badge-danger { background: rgba(239, 68, 68, 0.2); color: #f87171; }
    .badge-neutral { background: rgba(255, 255, 255, 0.1); color: #d1d5db; }
    .badge-muted { background: rgba(255, 255, 255, 0.05); color: #6b7280; }

    .card {
      background: rgba(17, 24, 39, 0.8);
      border: 1px solid var(--border-color, rgba(255, 255, 255, 0.1));
      border-radius: 12px;
      padding: 20px;
      backdrop-filter: blur(12px);
    }

    .filter-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 16px;
      gap: 16px;
      flex-wrap: wrap;
    }

    .filter-group {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .hint-text {
      font-size: 0.8125rem;
      color: var(--text-dim, #9ca3af);
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.875rem;
    }

    .data-table th {
      text-align: left;
      padding: 12px;
      font-size: 0.75rem;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-dim, #9ca3af);
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
    }

    .data-table td {
      padding: 12px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.05);
      color: var(--text-color, #f3f4f6);
    }

    .entity-pill {
      font-size: 0.75rem;
      font-weight: 600;
      padding: 3px 8px;
      border-radius: 6px;
      background: rgba(99, 102, 241, 0.15);
      color: #818cf8;
    }

    .condition-pill {
      font-size: 0.75rem;
      font-weight: 600;
      padding: 3px 8px;
      border-radius: 6px;
      background: rgba(234, 179, 8, 0.15);
      color: #facc15;
    }

    .type-pill {
      font-size: 0.75rem;
      font-weight: 600;
      padding: 2px 6px;
      border-radius: 4px;
    }
    .type-pill.text { background: rgba(59, 130, 246, 0.15); color: #60a5fa; }
    .type-pill.number { background: rgba(16, 185, 129, 0.15); color: #34d399; }
    .type-pill.date { background: rgba(245, 158, 11, 0.15); color: #fbbf24; }
    .type-pill.boolean { background: rgba(168, 85, 247, 0.15); color: #c084fc; }

    .template-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
      gap: 16px;
    }

    .template-card {
      background: rgba(31, 41, 55, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.08);
      border-radius: 10px;
      padding: 16px;
      display: flex;
      flex-direction: column;
      gap: 12px;
    }

    .template-card.is-default {
      border-color: rgba(16, 185, 129, 0.4);
      background: rgba(16, 185, 129, 0.05);
    }

    .template-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
    }

    .template-title {
      font-size: 1.125rem;
      font-weight: 700;
      margin: 0 0 4px 0;
    }

    .meta-row {
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 0.8125rem;
      margin-bottom: 4px;
    }

    .meta-label {
      color: var(--text-dim, #9ca3af);
      min-width: 90px;
    }

    .color-preview {
      width: 14px;
      height: 14px;
      border-radius: 3px;
      display: inline-block;
      border: 1px solid rgba(255, 255, 255, 0.2);
    }

    .terms-preview {
      font-size: 0.75rem;
      color: var(--text-dim, #9ca3af);
      background: rgba(0, 0, 0, 0.2);
      padding: 6px 10px;
      border-radius: 6px;
      margin-top: 6px;
    }

    .terms-preview p { margin: 2px 0 0 0; }

    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(0, 0, 0, 0.7);
      backdrop-filter: blur(6px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 16px;
    }

    .modal-dialog {
      background: #111827;
      border: 1px solid rgba(255, 255, 255, 0.15);
      border-radius: 12px;
      width: 100%;
      max-width: 500px;
      box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
    }

    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 20px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
    }

    .modal-header h2 { font-size: 1.25rem; margin: 0; }
    .close-btn { background: none; border: none; font-size: 1.5rem; color: #9ca3af; cursor: pointer; }

    .modal-body {
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 14px;
    }

    .modal-footer {
      padding: 14px 20px;
      border-top: 1px solid rgba(255, 255, 255, 0.1);
      display: flex;
      justify-content: flex-end;
      gap: 10px;
    }

    .form-group {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .form-group label {
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--text-dim, #9ca3af);
    }

    .form-checkbox {
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 0.875rem;
    }

    input, select, textarea {
      background: rgba(0, 0, 0, 0.4);
      border: 1px solid rgba(255, 255, 255, 0.15);
      border-radius: 6px;
      padding: 8px 12px;
      color: #fff;
      font-size: 0.875rem;
    }

    .color-picker-input {
      height: 38px;
      padding: 2px 6px;
      cursor: pointer;
    }

    .btn {
      padding: 8px 14px;
      border-radius: 6px;
      font-size: 0.875rem;
      font-weight: 600;
      cursor: pointer;
      border: 1px solid transparent;
      transition: all 0.2s;
    }

    .btn-primary { background: #3b82f6; color: #fff; }
    .btn-primary:hover { background: #2563eb; }

    .btn-outline { background: transparent; border-color: rgba(255, 255, 255, 0.2); color: #e5e7eb; }
    .btn-outline:hover { background: rgba(255, 255, 255, 0.05); }

    .btn-success { background: #10b981; color: #fff; }
    .btn-danger { background: #ef4444; color: #fff; }

    .btn-sm { padding: 4px 10px; font-size: 0.75rem; }
    .btn-icon { background: none; border: none; cursor: pointer; font-size: 1rem; }

    .actions-cell {
      display: flex;
      gap: 6px;
    }
  `]
})
export class CustomizationComponent implements OnInit {
  private readonly customizationService = inject(CustomizationService);
  private readonly toast = inject(ToastService);

  activeTab = signal<'fields' | 'labels' | 'templates' | 'workflow'>('fields');

  customFields = signal<CustomFieldDefinitionDto[]>([]);
  labelOverrides = signal<LabelOverrideDto[]>([]);
  templates = signal<DocumentTemplateDto[]>([]);
  approvalRules = signal<ApprovalRuleDto[]>([]);
  pendingApprovals = signal<ApprovalRequestDto[]>([]);

  selectedEntityType = '';

  // Modals
  showFieldModal = signal(false);
  showLabelModal = signal(false);
  showRuleModal = signal(false);
  showTemplateModal = signal(false);

  newField = {
    entityType: 'Customer',
    fieldName: '',
    label: '',
    fieldType: 'Text' as CustomFieldType,
    isRequired: false
  };

  newLabel = {
    category: 'Terminology',
    key: '',
    defaultValue: '',
    customValue: ''
  };

  newRule = {
    entityType: 'SalesOrder',
    ruleName: '',
    triggerCondition: 'AmountGreaterThan' as WorkflowTriggerCondition,
    thresholdValue: 50000,
    requiredApproverRole: 'Manager'
  };

  newTemplate = {
    documentType: 'SalesInvoice',
    templateName: '',
    primaryColorHex: '#3B82F6',
    termsAndConditions: '',
    isDefault: false
  };

  ngOnInit(): void {
    this.loadCustomFields();
    this.loadLabels();
    this.loadTemplates();
    this.loadRules();
    this.loadPendingApprovals();
  }

  setActiveTab(tab: 'fields' | 'labels' | 'templates' | 'workflow'): void {
    this.activeTab.set(tab);
  }

  loadCustomFields(): void {
    this.customizationService.getCustomFields(this.selectedEntityType || undefined).subscribe({
      next: (res) => {
        if (res.success) this.customFields.set(res.data);
      },
      error: () => this.toast.showError('Failed to load custom fields')
    });
  }

  loadLabels(): void {
    this.customizationService.getLabels().subscribe({
      next: (res) => {
        if (res.success) this.labelOverrides.set(res.data);
      },
      error: () => this.toast.showError('Failed to load labels')
    });
  }

  loadTemplates(): void {
    this.customizationService.getDocumentTemplates().subscribe({
      next: (res) => {
        if (res.success) this.templates.set(res.data);
      },
      error: () => this.toast.showError('Failed to load document templates')
    });
  }

  loadRules(): void {
    this.customizationService.getRules().subscribe({
      next: (res) => {
        if (res.success) this.approvalRules.set(res.data);
      },
      error: () => this.toast.showError('Failed to load approval rules')
    });
  }

  loadPendingApprovals(): void {
    this.customizationService.getPendingApprovals().subscribe({
      next: (res) => {
        if (res.success) this.pendingApprovals.set(res.data);
      },
      error: () => this.toast.showError('Failed to load pending approvals')
    });
  }

  openFieldModal(): void {
    this.newField = {
      entityType: this.selectedEntityType || 'Customer',
      fieldName: '',
      label: '',
      fieldType: 'Text',
      isRequired: false
    };
    this.showFieldModal.set(true);
  }

  openLabelModal(): void {
    this.newLabel = {
      category: 'Terminology',
      key: '',
      defaultValue: '',
      customValue: ''
    };
    this.showLabelModal.set(true);
  }

  openRuleModal(): void {
    this.newRule = {
      entityType: 'SalesOrder',
      ruleName: '',
      triggerCondition: 'AmountGreaterThan',
      thresholdValue: 50000,
      requiredApproverRole: 'Manager'
    };
    this.showRuleModal.set(true);
  }

  openTemplateModal(): void {
    this.newTemplate = {
      documentType: 'SalesInvoice',
      templateName: '',
      primaryColorHex: '#3B82F6',
      termsAndConditions: '',
      isDefault: false
    };
    this.showTemplateModal.set(true);
  }

  closeModals(): void {
    this.showFieldModal.set(false);
    this.showLabelModal.set(false);
    this.showRuleModal.set(false);
    this.showTemplateModal.set(false);
  }

  saveCustomField(): void {
    if (!this.newField.fieldName.trim() || !this.newField.label.trim()) {
      this.toast.showError('Please enter a field name and label');
      return;
    }
    this.customizationService.createCustomField(this.newField).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Custom field created successfully');
          this.closeModals();
          this.loadCustomFields();
        }
      },
      error: (err) => {
        const msg = err.error?.errors?.[0]?.message || 'Failed to create custom field';
        this.toast.showError(msg);
      }
    });
  }

  deleteCustomField(field: CustomFieldDefinitionDto): void {
    if (confirm(`Are you sure you want to delete custom field "${field.label}"?`)) {
      this.customizationService.deleteCustomField(field.id).subscribe({
        next: () => {
          this.toast.showSuccess('Custom field removed');
          this.loadCustomFields();
        },
        error: () => this.toast.showError('Failed to delete custom field')
      });
    }
  }

  saveLabelOverride(): void {
    if (!this.newLabel.key.trim() || !this.newLabel.customValue.trim()) {
      this.toast.showError('Please specify key and custom value');
      return;
    }
    this.customizationService.setLabelOverride(this.newLabel).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Terminology override saved');
          this.closeModals();
          this.loadLabels();
        }
      },
      error: () => this.toast.showError('Failed to save label override')
    });
  }

  resetLabel(key: string): void {
    this.customizationService.resetLabelOverride(key).subscribe({
      next: () => {
        this.toast.showSuccess('Term reset to default');
        this.loadLabels();
      },
      error: () => this.toast.showError('Failed to reset label')
    });
  }

  saveRule(): void {
    if (!this.newRule.ruleName.trim()) {
      this.toast.showError('Please enter rule name');
      return;
    }
    this.customizationService.createRule(this.newRule).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Approval rule established');
          this.closeModals();
          this.loadRules();
        }
      },
      error: () => this.toast.showError('Failed to create approval rule')
    });
  }

  deleteRule(rule: ApprovalRuleDto): void {
    if (confirm(`Delete rule "${rule.ruleName}"?`)) {
      this.customizationService.deleteRule(rule.id).subscribe({
        next: () => {
          this.toast.showSuccess('Approval rule removed');
          this.loadRules();
        },
        error: () => this.toast.showError('Failed to delete rule')
      });
    }
  }

  saveTemplate(): void {
    if (!this.newTemplate.templateName.trim()) {
      this.toast.showError('Please enter template name');
      return;
    }
    this.customizationService.createDocumentTemplate(this.newTemplate).subscribe({
      next: (res) => {
        if (res.success) {
          this.toast.showSuccess('Document template created');
          this.closeModals();
          this.loadTemplates();
        }
      },
      error: () => this.toast.showError('Failed to create template')
    });
  }

  deleteTemplate(tpl: DocumentTemplateDto): void {
    if (confirm(`Delete template "${tpl.templateName}"?`)) {
      this.customizationService.deleteDocumentTemplate(tpl.id).subscribe({
        next: () => {
          this.toast.showSuccess('Template deleted');
          this.loadTemplates();
        },
        error: () => this.toast.showError('Failed to delete template')
      });
    }
  }

  reviewApproval(req: ApprovalRequestDto, approve: boolean): void {
    const action = approve ? 'approve' : 'reject';
    const comments = prompt(`Enter comments to ${action} this transaction (optional):`, approve ? 'Approved' : 'Rejected');
    if (comments === null) return; // user cancelled prompt

    this.customizationService.reviewApproval(req.id, { approve, comments }).subscribe({
      next: () => {
        this.toast.showSuccess(`Transaction ${approve ? 'approved' : 'rejected'} successfully`);
        this.loadPendingApprovals();
      },
      error: () => this.toast.showError(`Failed to ${action} request`)
    });
  }

  formatCondition(condition: WorkflowTriggerCondition): string {
    switch (condition) {
      case 'AmountGreaterThan': return 'Amount > Threshold';
      case 'DiscountPercentGreaterThan': return 'Discount % > Threshold';
      case 'CreditLimitExceeded': return 'Credit Limit Exceeded';
      default: return condition;
    }
  }
}
