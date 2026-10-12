import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { Party, PartyDetail, PartyType, CreatePartyRequest, UpdatePartyRequest } from '../../core/models/master-data.models';

@Component({
  selector: 'app-parties',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Parties Directory</h1>
          <p class="page-subtitle">Unified directory for Customers, Suppliers, GSTIN compliance, and Credit terms</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canManage()" class="btn btn-primary" (click)="openCreateModal()" id="btn-add-party">
            <span>+ Add Party</span>
          </button>
        </div>
      </div>

      <!-- Type Filter Tabs & Search -->
      <div class="glass-panel toolbar">
        <div class="type-tabs">
          <button
            class="tab-btn"
            [class.active]="selectedType === null"
            (click)="setTypeFilter(null)">
            All Parties
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedType === PartyType.Customer"
            (click)="setTypeFilter(PartyType.Customer)">
            🏢 Customers
          </button>
          <button
            class="tab-btn"
            [class.active]="selectedType === PartyType.Supplier"
            (click)="setTypeFilter(PartyType.Supplier)">
            🏭 Suppliers
          </button>
        </div>

        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="form-control"
            placeholder="Search by name, code, GSTIN, or city..."
            [(ngModel)]="searchQuery"
            (ngModelChange)="onSearchChange()"
            id="input-party-search"
          />
        </div>
      </div>

      <!-- Error / Alert Message -->
      <div *ngIf="errorMessage()" class="alert alert-danger">
        {{ errorMessage() }}
      </div>

      <!-- Parties Table -->
      <div class="glass-panel table-wrapper">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading parties...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table" id="table-parties">
          <thead>
            <tr>
              <th>Party Code</th>
              <th>Company Name</th>
              <th>Relationship</th>
              <th>GSTIN / Tax ID</th>
              <th>PAN Number</th>
              <th>Location</th>
              <th>Credit Terms</th>
              <th>Contact Details</th>
              <th>Status</th>
              <th *ngIf="canManage()">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let p of parties()" [class.row-inactive]="!p.isActive">
              <td class="font-mono font-bold text-accent">{{ p.code }}</td>
              <td>
                <div class="party-info">
                  <span class="company-name">{{ p.name }}</span>
                  <span *ngIf="p.contactPerson" class="contact-sub">Attn: {{ p.contactPerson }}</span>
                </div>
              </td>
              <td>
                <span class="badge" [ngClass]="getPartyTypeBadgeClass(p.partyType)">
                  {{ getPartyTypeName(p.partyType) }}
                </span>
              </td>
              <td>
                <div *ngIf="p.gstNumber" class="gstin-badge">
                  <span class="gstin-code font-mono">{{ p.gstNumber }}</span>
                  <span class="badge-mini text-success">✓ Verified</span>
                </div>
                <span *ngIf="!p.gstNumber" class="text-dim">Unregistered</span>
              </td>
              <td>
                <span *ngIf="p.panNumber" class="font-mono text-dim">{{ p.panNumber }}</span>
                <span *ngIf="!p.panNumber" class="text-dim">-</span>
              </td>
              <td>
                <div class="location-info">
                  <span>{{ p.city || '-' }}</span>
                  <span *ngIf="p.stateCode" class="state-pill">{{ p.state }} ({{ p.stateCode }})</span>
                </div>
              </td>
              <td>
                <div class="credit-pill">
                  <span class="font-bold">₹{{ p.creditLimit | number:'1.0-0' }}</span>
                  <span class="credit-days">{{ p.creditDays }} days</span>
                </div>
              </td>
              <td>
                <div class="contact-info">
                  <span *ngIf="p.phone">📞 {{ p.phone }}</span>
                  <span *ngIf="p.email">✉️ {{ p.email }}</span>
                  <span *ngIf="!p.phone && !p.email" class="text-dim">-</span>
                </div>
              </td>
              <td>
                <span class="badge" [ngClass]="p.isActive ? 'badge-success' : 'badge-danger'">
                  {{ p.isActive ? 'Active' : 'Inactive' }}
                </span>
              </td>
              <td *ngIf="canManage()">
                <div class="action-buttons">
                  <button class="btn-icon" title="Edit Party" (click)="openEditModal(p)">✏️</button>
                  <button
                    class="btn-icon"
                    [title]="p.isActive ? 'Deactivate' : 'Activate'"
                    (click)="toggleStatus(p)">
                    {{ p.isActive ? '🚫' : '✅' }}
                  </button>
                </div>
              </td>
            </tr>

            <tr *ngIf="parties().length === 0">
              <td colspan="10" class="empty-state">
                <span class="empty-icon">👥</span>
                <h3>No parties found</h3>
                <p>Register your customers and polymer suppliers to begin trading transactions.</p>
              </td>
            </tr>
          </tbody>
        </table>

        <!-- Pagination -->
        <div *ngIf="!isLoading() && totalCount() > 0" class="pagination-bar">
          <span class="pagination-info">Showing {{ parties().length }} of {{ totalCount() }} parties</span>
          <div class="pagination-controls">
            <button class="btn btn-outline" [disabled]="page() <= 1" (click)="setPage(page() - 1)">Previous</button>
            <span class="page-number">Page {{ page() }}</span>
            <button class="btn btn-outline" [disabled]="parties().length < pageSize" (click)="setPage(page() + 1)">Next</button>
          </div>
        </div>
      </div>

      <!-- Add / Edit Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-card modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2 class="modal-title">{{ isEditing() ? 'Edit Party Profile' : 'Register New Party' }}</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveParty()">
            <div class="modal-body">
              <div class="form-grid">
                <!-- Code & Name -->
                <div class="form-group">
                  <label class="form-label">Party Code *</label>
                  <input
                    type="text"
                    class="form-control font-mono"
                    placeholder="e.g. CUST-001 or SUPP-001"
                    [(ngModel)]="formCode"
                    name="formCode"
                    [disabled]="isEditing()"
                    required
                  />
                </div>

                <div class="form-group">
                  <label class="form-label">Company / Legal Entity Name *</label>
                  <input
                    type="text"
                    class="form-control"
                    placeholder="e.g. Reliance Petrochemicals Ltd"
                    [(ngModel)]="formName"
                    name="formName"
                    required
                  />
                </div>

                <!-- Relationship Type -->
                <div class="form-group">
                  <label class="form-label">Party Relationship Type *</label>
                  <select class="form-control" [(ngModel)]="formPartyType" name="formPartyType" required>
                    <option [ngValue]="PartyType.Customer">Customer (Buyer)</option>
                    <option [ngValue]="PartyType.Supplier">Supplier (Vendor)</option>
                    <option [ngValue]="PartyType.Both">Both (Customer & Supplier)</option>
                  </select>
                </div>

                <!-- GSTIN & PAN -->
                <div class="form-group">
                  <label class="form-label">GSTIN (15 Chars)</label>
                  <input
                    type="text"
                    class="form-control font-mono"
                    placeholder="e.g. 27AABCU9603R1ZM"
                    [(ngModel)]="formGstNumber"
                    name="formGstNumber"
                    (ngModelChange)="onGstChange($event)"
                    maxlength="15"
                  />
                </div>

                <div class="form-group">
                  <label class="form-label">PAN Number</label>
                  <input
                    type="text"
                    class="form-control font-mono"
                    placeholder="e.g. AABCU9603R"
                    [(ngModel)]="formPanNumber"
                    name="formPanNumber"
                    maxlength="10"
                  />
                </div>

                <!-- State & City -->
                <div class="form-group">
                  <label class="form-label">GST State</label>
                  <select class="form-control" [(ngModel)]="formStateCode" (ngModelChange)="onStateChange($event)" name="formStateCode">
                    <option value="">Select State</option>
                    <option *ngFor="let s of indianStates" [value]="s.code">{{ s.name }} ({{ s.code }})</option>
                  </select>
                </div>

                <div class="form-group">
                  <label class="form-label">City</label>
                  <input type="text" class="form-control" placeholder="e.g. Mumbai, Ahmedabad" [(ngModel)]="formCity" name="formCity" />
                </div>

                <div class="form-group">
                  <label class="form-label">Postal Code (PIN)</label>
                  <input type="text" class="form-control font-mono" placeholder="e.g. 400001" [(ngModel)]="formPostalCode" name="formPostalCode" />
                </div>

                <div class="form-group full-width">
                  <label class="form-label">Billing Address</label>
                  <textarea class="form-control" rows="2" placeholder="Full registered invoice address" [(ngModel)]="formBillingAddress" name="formBillingAddress"></textarea>
                </div>

                <!-- Credit Terms -->
                <div class="form-group">
                  <label class="form-label">Credit Limit (₹)</label>
                  <input type="number" step="1000" class="form-control" [(ngModel)]="formCreditLimit" name="formCreditLimit" />
                </div>

                <div class="form-group">
                  <label class="form-label">Payment Terms (Days)</label>
                  <input type="number" class="form-control" placeholder="e.g. 30" [(ngModel)]="formCreditDays" name="formCreditDays" />
                </div>

                <!-- Contact Details -->
                <div class="form-group">
                  <label class="form-label">Contact Person</label>
                  <input type="text" class="form-control" placeholder="Key contact person" [(ngModel)]="formContactPerson" name="formContactPerson" />
                </div>

                <div class="form-group">
                  <label class="form-label">Phone / Mobile</label>
                  <input type="text" class="form-control" placeholder="+91 98200 12345" [(ngModel)]="formPhone" name="formPhone" />
                </div>

                <div class="form-group full-width">
                  <label class="form-label">Official Email</label>
                  <input type="email" class="form-control" placeholder="accounts@company.com" [(ngModel)]="formEmail" name="formEmail" />
                </div>
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-outline" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSubmitting()">
                {{ isSubmitting() ? 'Saving...' : (isEditing() ? 'Update Party' : 'Register Party') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .page-container {
      display: flex;
      flex-direction: column;
      gap: 24px;
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .page-title {
      font-size: 1.75rem;
      font-weight: 800;
      color: #ffffff;
      margin: 0;
    }

    .page-subtitle {
      color: var(--text-muted);
      margin: 4px 0 0 0;
      font-size: 0.875rem;
    }

    .toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 16px;
      padding: 12px 16px;
      flex-wrap: wrap;
    }

    .type-tabs {
      display: flex;
      gap: 6px;
      background: rgba(255, 255, 255, 0.04);
      padding: 4px;
      border-radius: var(--radius-md);
    }

    .tab-btn {
      background: transparent;
      border: none;
      color: var(--text-muted);
      padding: 6px 14px;
      border-radius: var(--radius-sm);
      font-size: 0.8125rem;
      font-weight: 600;
      cursor: pointer;
      transition: var(--transition);
    }

    .tab-btn.active {
      background: var(--primary);
      color: #ffffff;
    }

    .search-box {
      position: relative;
      flex: 1;
      max-width: 360px;
    }

    .search-icon {
      position: absolute;
      left: 12px;
      top: 50%;
      transform: translateY(-50%);
      font-size: 0.875rem;
      pointer-events: none;
    }

    .search-box input {
      padding-left: 36px;
    }

    .table-wrapper {
      padding: 0;
      overflow-x: auto;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: left;
    }

    .data-table th {
      padding: 14px 16px;
      background: rgba(255, 255, 255, 0.02);
      border-bottom: 1px solid var(--border-color);
      color: var(--text-dim);
      font-size: 0.75rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .data-table td {
      padding: 14px 16px;
      border-bottom: 1px solid rgba(255, 255, 255, 0.04);
      font-size: 0.875rem;
      color: var(--text-main);
    }

    .data-table tbody tr:hover {
      background: rgba(255, 255, 255, 0.02);
    }

    .row-inactive {
      opacity: 0.6;
    }

    .party-info {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .company-name {
      font-weight: 700;
      color: #ffffff;
    }

    .contact-sub {
      font-size: 0.75rem;
      color: var(--text-dim);
    }

    .gstin-badge {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .gstin-code {
      font-weight: 600;
    }

    .badge-mini {
      font-size: 0.625rem;
      font-weight: 700;
    }

    .location-info {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .state-pill {
      font-size: 0.6875rem;
      color: var(--text-dim);
    }

    .credit-pill {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .credit-days {
      font-size: 0.6875rem;
      color: #818cf8;
      font-weight: 600;
    }

    .contact-info {
      display: flex;
      flex-direction: column;
      gap: 2px;
      font-size: 0.75rem;
      color: var(--text-dim);
    }

    .action-buttons {
      display: flex;
      gap: 8px;
    }

    .btn-icon {
      background: transparent;
      border: 1px solid var(--border-color);
      border-radius: var(--radius-sm);
      padding: 6px;
      cursor: pointer;
      transition: var(--transition);
      font-size: 0.875rem;
    }

    .btn-icon:hover {
      background: rgba(255, 255, 255, 0.08);
      border-color: var(--primary);
    }

    .pagination-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 20px;
      border-top: 1px solid var(--border-color);
    }

    .pagination-info {
      font-size: 0.8125rem;
      color: var(--text-dim);
    }

    .pagination-controls {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .page-number {
      font-size: 0.875rem;
      font-weight: 600;
    }

    /* Modal */
    .modal-backdrop {
      position: fixed;
      top: 0;
      left: 0;
      width: 100vw;
      height: 100vh;
      background: rgba(0, 0, 0, 0.75);
      backdrop-filter: blur(8px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
    }

    .modal-card {
      background: #111827;
      border: 1px solid var(--border-color);
      border-radius: var(--radius-lg);
      width: 90%;
      max-height: 90vh;
      overflow-y: auto;
      box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
    }

    .modal-lg {
      max-width: 800px;
    }

    .modal-header {
      padding: 20px 24px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid var(--border-color);
    }

    .modal-title {
      font-size: 1.25rem;
      font-weight: 700;
      margin: 0;
    }

    .close-btn {
      background: transparent;
      border: none;
      color: var(--text-dim);
      font-size: 1.25rem;
      cursor: pointer;
    }

    .modal-body {
      padding: 24px;
    }

    .form-grid {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 16px;
    }

    .full-width {
      grid-column: span 2;
    }

    .modal-footer {
      padding: 16px 24px;
      display: flex;
      justify-content: flex-end;
      gap: 12px;
      border-top: 1px solid var(--border-color);
    }

    .loading-state, .empty-state {
      padding: 60px 20px;
      text-align: center;
      color: var(--text-dim);
    }

    .empty-icon {
      font-size: 3rem;
      display: block;
      margin-bottom: 12px;
    }
  `]
})
export class PartiesComponent implements OnInit {
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly PartyType = PartyType;
  readonly parties = signal<Party[]>([]);
  readonly totalCount = signal<number>(0);
  readonly page = signal<number>(1);
  readonly pageSize = 20;

  readonly isLoading = signal<boolean>(false);
  readonly isSubmitting = signal<boolean>(false);
  readonly isModalOpen = signal<boolean>(false);
  readonly isEditing = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);

  // Filters
  searchQuery: string = '';
  selectedType: PartyType | null = null;

  // Form Fields
  editingPartyId: string | null = null;
  formCode: string = '';
  formName: string = '';
  formPartyType: PartyType = PartyType.Customer;
  formGstNumber: string = '';
  formPanNumber: string = '';
  formState: string = '';
  formStateCode: string = '';
  formCity: string = '';
  formPostalCode: string = '';
  formBillingAddress: string = '';
  formCreditLimit: number = 0;
  formCreditDays: number = 30;
  formContactPerson: string = '';
  formPhone: string = '';
  formEmail: string = '';

  readonly indianStates = [
    { code: '27', name: 'Maharashtra' },
    { code: '24', name: 'Gujarat' },
    { code: '07', name: 'Delhi' },
    { code: '29', name: 'Karnataka' },
    { code: '33', name: 'Tamil Nadu' },
    { code: '09', name: 'Uttar Pradesh' },
    { code: '06', name: 'Haryana' },
    { code: '19', name: 'West Bengal' },
    { code: '36', name: 'Telangana' },
    { code: '08', name: 'Rajasthan' }
  ];

  readonly canManage = () => this.authService.hasPermission('PARTY_MANAGE');

  ngOnInit(): void {
    this.loadParties();
  }

  loadParties(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.masterDataService.getParties(
      this.searchQuery,
      this.selectedType || undefined,
      undefined,
      undefined,
      this.page(),
      this.pageSize
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success) {
          this.parties.set(res.data);
          this.totalCount.set(res.meta?.totalCount || res.data.length);
        } else {
          this.errorMessage.set(res.errors[0]?.message || 'Failed to load parties');
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.errors?.[0]?.message || 'Server error loading parties');
      }
    });
  }

  setTypeFilter(type: PartyType | null): void {
    this.selectedType = type;
    this.page.set(1);
    this.loadParties();
  }

  onSearchChange(): void {
    this.page.set(1);
    this.loadParties();
  }

  setPage(newPage: number): void {
    this.page.set(newPage);
    this.loadParties();
  }

  getPartyTypeName(type: PartyType): string {
    switch (type) {
      case PartyType.Customer: return 'Customer';
      case PartyType.Supplier: return 'Supplier';
      case PartyType.Both: return 'Customer & Supplier';
      default: return 'Party';
    }
  }

  getPartyTypeBadgeClass(type: PartyType): string {
    switch (type) {
      case PartyType.Customer: return 'badge-success';
      case PartyType.Supplier: return 'badge-primary';
      case PartyType.Both: return 'badge-secondary';
      default: return 'badge-secondary';
    }
  }

  onGstChange(gst: string): void {
    if (!gst) return;
    const cleanGst = gst.trim().toUpperCase();
    this.formGstNumber = cleanGst;

    if (cleanGst.length >= 2) {
      const statePrefix = cleanGst.substring(0, 2);
      const matched = this.indianStates.find(s => s.code === statePrefix);
      if (matched) {
        this.formStateCode = matched.code;
        this.formState = matched.name;
      }
    }

    if (cleanGst.length >= 12) {
      this.formPanNumber = cleanGst.substring(2, 10);
    }
  }

  onStateChange(code: string): void {
    const matched = this.indianStates.find(s => s.code === code);
    if (matched) {
      this.formState = matched.name;
    }
  }

  openCreateModal(): void {
    this.isEditing.set(false);
    this.editingPartyId = null;
    this.formCode = '';
    this.formName = '';
    this.formPartyType = PartyType.Customer;
    this.formGstNumber = '';
    this.formPanNumber = '';
    this.formState = 'Maharashtra';
    this.formStateCode = '27';
    this.formCity = 'Mumbai';
    this.formPostalCode = '';
    this.formBillingAddress = '';
    this.formCreditLimit = 500000;
    this.formCreditDays = 30;
    this.formContactPerson = '';
    this.formPhone = '';
    this.formEmail = '';
    this.isModalOpen.set(true);
  }

  openEditModal(p: Party): void {
    this.isEditing.set(true);
    this.editingPartyId = p.id;
    this.formCode = p.code;
    this.formName = p.name;
    this.formPartyType = p.partyType;
    this.formGstNumber = p.gstNumber || '';
    this.formPanNumber = p.panNumber || '';
    this.formState = p.state || '';
    this.formStateCode = p.stateCode || '';
    this.formCity = p.city || '';
    this.formPostalCode = '';
    this.formBillingAddress = '';
    this.formCreditLimit = p.creditLimit;
    this.formCreditDays = p.creditDays;
    this.formContactPerson = p.contactPerson || '';
    this.formPhone = p.phone || '';
    this.formEmail = p.email || '';

    this.masterDataService.getPartyById(p.id).subscribe({
      next: res => {
        if (res.success) {
          this.formBillingAddress = res.data.billingAddress || '';
          this.formPostalCode = res.data.postalCode || '';
        }
      }
    });

    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  saveParty(): void {
    this.isSubmitting.set(true);

    if (this.isEditing() && this.editingPartyId) {
      const req: UpdatePartyRequest = {
        name: this.formName,
        partyType: this.formPartyType,
        gstNumber: this.formGstNumber || undefined,
        panNumber: this.formPanNumber || undefined,
        email: this.formEmail || undefined,
        phone: this.formPhone || undefined,
        contactPerson: this.formContactPerson || undefined,
        billingAddress: this.formBillingAddress || undefined,
        shippingAddress: this.formBillingAddress || undefined,
        city: this.formCity || undefined,
        state: this.formState || undefined,
        stateCode: this.formStateCode || undefined,
        postalCode: this.formPostalCode || undefined,
        country: 'IND'
      };

      this.masterDataService.updateParty(this.editingPartyId, req).subscribe({
        next: res => {
          this.isSubmitting.set(false);
          if (res.success) {
            // Also update credit terms
            this.masterDataService.updateCreditTerms(this.editingPartyId!, this.formCreditLimit, this.formCreditDays).subscribe();
            this.closeModal();
            this.loadParties();
          } else {
            alert(res.errors[0]?.message || 'Update failed');
          }
        },
        error: err => {
          this.isSubmitting.set(false);
          alert(err.error?.errors?.[0]?.message || 'Update failed');
        }
      });
    } else {
      const req: CreatePartyRequest = {
        code: this.formCode,
        name: this.formName,
        partyType: this.formPartyType,
        gstNumber: this.formGstNumber || undefined,
        panNumber: this.formPanNumber || undefined,
        email: this.formEmail || undefined,
        phone: this.formPhone || undefined,
        contactPerson: this.formContactPerson || undefined,
        billingAddress: this.formBillingAddress || undefined,
        shippingAddress: this.formBillingAddress || undefined,
        city: this.formCity || undefined,
        state: this.formState || undefined,
        stateCode: this.formStateCode || undefined,
        postalCode: this.formPostalCode || undefined,
        country: 'IND',
        creditLimit: this.formCreditLimit,
        creditDays: this.formCreditDays,
        currencyCode: 'INR'
      };

      this.masterDataService.createParty(req).subscribe({
        next: res => {
          this.isSubmitting.set(false);
          if (res.success) {
            this.closeModal();
            this.loadParties();
          } else {
            alert(res.errors[0]?.message || 'Creation failed');
          }
        },
        error: err => {
          this.isSubmitting.set(false);
          alert(err.error?.errors?.[0]?.message || 'Creation failed');
        }
      });
    }
  }

  toggleStatus(p: Party): void {
    if (!confirm(`Are you sure you want to ${p.isActive ? 'deactivate' : 'activate'} ${p.name}?`)) return;

    this.masterDataService.togglePartyStatus(p.id, !p.isActive).subscribe({
      next: res => {
        if (res.success) this.loadParties();
      }
    });
  }
}
