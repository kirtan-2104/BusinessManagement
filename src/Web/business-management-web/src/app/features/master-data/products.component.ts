import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MasterDataService } from '../../core/services/master-data.service';
import { AuthService } from '../../core/services/auth.service';
import { Product, Category, UnitOfMeasure, CreateProductRequest, UpdateProductRequest } from '../../core/models/master-data.models';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="page-container">
      <!-- Header -->
      <div class="page-header">
        <div>
          <h1 class="page-title">Product Catalog</h1>
          <p class="page-subtitle">Manage plastic polymers, raw materials, dual-unit conversions, and multi-currency pricing</p>
        </div>
        <div class="header-actions">
          <button *ngIf="canManage()" class="btn btn-primary" (click)="openCreateModal()" id="btn-add-product">
            <span>+ Add Product</span>
          </button>
        </div>
      </div>

      <!-- Filters & Search Toolbar -->
      <div class="glass-panel filter-toolbar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input
            type="text"
            class="form-control"
            placeholder="Search by code, polymer name, or HSN..."
            [(ngModel)]="searchQuery"
            (ngModelChange)="onSearchChange()"
            id="input-product-search"
          />
        </div>

        <div class="filter-group">
          <select class="form-control" [(ngModel)]="selectedCategoryId" (change)="loadProducts()" id="select-category-filter">
            <option [ngValue]="null">All Categories</option>
            <option *ngFor="let cat of categories()" [ngValue]="cat.id">{{ cat.name }}</option>
          </select>

          <select class="form-control" [(ngModel)]="statusFilter" (change)="loadProducts()" id="select-status-filter">
            <option [ngValue]="null">All Status</option>
            <option [ngValue]="true">Active Only</option>
            <option [ngValue]="false">Inactive Only</option>
          </select>
        </div>
      </div>

      <!-- Error / Alert Message -->
      <div *ngIf="errorMessage()" class="alert alert-danger" style="margin-bottom: 20px;">
        {{ errorMessage() }}
      </div>

      <!-- Products Table -->
      <div class="glass-panel table-wrapper">
        <div *ngIf="isLoading()" class="loading-state">
          <div class="spinner"></div>
          <p>Loading catalog items...</p>
        </div>

        <table *ngIf="!isLoading()" class="data-table" id="table-products">
          <thead>
            <tr>
              <th>Item Code</th>
              <th>Product / Polymer Name</th>
              <th>Category</th>
              <th>Base Unit</th>
              <th>Dual Unit Conversion</th>
              <th>Purchase Price</th>
              <th>Selling Price</th>
              <th>GST Rate</th>
              <th>Polymer Attributes</th>
              <th>Status</th>
              <th *ngIf="canManage()">Actions</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let p of products()" [class.row-inactive]="!p.isActive">
              <td class="font-mono font-bold text-accent">{{ p.code }}</td>
              <td>
                <div class="product-info">
                  <span class="product-name">{{ p.name }}</span>
                  <span *ngIf="p.hsnCode" class="hsn-pill">HSN: {{ p.hsnCode }}</span>
                </div>
              </td>
              <td>
                <span class="category-pill">{{ p.categoryName || 'Unassigned' }}</span>
              </td>
              <td><span class="badge badge-unit">{{ p.baseUnitCode }}</span></td>
              <td>
                <span *ngIf="p.secondaryUnitCode && p.conversionFactor" class="badge badge-dual-unit">
                  1 {{ p.secondaryUnitCode }} = {{ p.conversionFactor }} {{ p.baseUnitCode }}
                </span>
                <span *ngIf="!p.secondaryUnitCode" class="text-dim">Single unit</span>
              </td>
              <td class="font-bold">₹{{ p.purchasePrice | number:'1.2-2' }}</td>
              <td class="font-bold text-success">₹{{ p.sellingPrice | number:'1.2-2' }}</td>
              <td>{{ p.gstRatePercent }}%</td>
              <td>
                <div class="attribute-badges">
                  <span *ngFor="let attr of parseAttributes(p.attributesJson)" class="attr-pill">
                    <strong>{{ attr.key }}:</strong> {{ attr.value }}
                  </span>
                </div>
              </td>
              <td>
                <span class="badge" [ngClass]="p.isActive ? 'badge-success' : 'badge-danger'">
                  {{ p.isActive ? 'Active' : 'Inactive' }}
                </span>
              </td>
              <td *ngIf="canManage()">
                <div class="action-buttons">
                  <button class="btn-icon" title="Edit Product" (click)="openEditModal(p)">✏️</button>
                  <button
                    class="btn-icon"
                    [title]="p.isActive ? 'Deactivate' : 'Activate'"
                    (click)="toggleStatus(p)">
                    {{ p.isActive ? '🚫' : '✅' }}
                  </button>
                </div>
              </td>
            </tr>

            <tr *ngIf="products().length === 0">
              <td colspan="11" class="empty-state">
                <span class="empty-icon">📦</span>
                <h3>No products found</h3>
                <p>Try adjusting your search filters or add a new polymer / item to the catalog.</p>
              </td>
            </tr>
          </tbody>
        </table>

        <!-- Pagination -->
        <div *ngIf="!isLoading() && totalCount() > 0" class="pagination-bar">
          <span class="pagination-info">Showing {{ products().length }} of {{ totalCount() }} items</span>
          <div class="pagination-controls">
            <button class="btn btn-outline" [disabled]="page() <= 1" (click)="setPage(page() - 1)">Previous</button>
            <span class="page-number">Page {{ page() }}</span>
            <button class="btn btn-outline" [disabled]="products().length < pageSize" (click)="setPage(page() + 1)">Next</button>
          </div>
        </div>
      </div>

      <!-- Create / Edit Modal -->
      <div *ngIf="isModalOpen()" class="modal-backdrop" (click)="closeModal()">
        <div class="modal-card modal-lg" (click)="$event.stopPropagation()">
          <div class="modal-header">
            <h2 class="modal-title">{{ isEditing() ? 'Edit Product' : 'Add New Product' }}</h2>
            <button class="close-btn" (click)="closeModal()">✕</button>
          </div>

          <form (ngSubmit)="saveProduct()">
            <div class="modal-body">
              <div class="form-grid">
                <!-- Code & Name -->
                <div class="form-group">
                  <label class="form-label">Product Code *</label>
                  <input
                    type="text"
                    class="form-control font-mono"
                    placeholder="e.g. PP-RAF-01"
                    [(ngModel)]="formCode"
                    name="formCode"
                    [disabled]="isEditing()"
                    required
                  />
                </div>

                <div class="form-group">
                  <label class="form-label">Product Name *</label>
                  <input
                    type="text"
                    class="form-control"
                    placeholder="e.g. Polypropylene Raffia Grade"
                    [(ngModel)]="formName"
                    name="formName"
                    required
                  />
                </div>

                <!-- Category & HSN -->
                <div class="form-group">
                  <label class="form-label">Category</label>
                  <select class="form-control" [(ngModel)]="formCategoryId" name="formCategoryId">
                    <option [ngValue]="null">None</option>
                    <option *ngFor="let cat of categories()" [ngValue]="cat.id">{{ cat.name }}</option>
                  </select>
                </div>

                <div class="form-group">
                  <label class="form-label">HSN/SAC Tax Code</label>
                  <input
                    type="text"
                    class="form-control font-mono"
                    placeholder="e.g. 39021000"
                    [(ngModel)]="formHsnCode"
                    name="formHsnCode"
                  />
                </div>

                <!-- Units -->
                <div class="form-group">
                  <label class="form-label">Base Unit of Measure *</label>
                  <select class="form-control" [(ngModel)]="formBaseUnitCode" name="formBaseUnitCode" [disabled]="isEditing()" required>
                    <option *ngFor="let u of units()" [value]="u.code">{{ u.name }} ({{ u.code }})</option>
                  </select>
                </div>

                <div class="form-group">
                  <label class="form-label">Secondary Packing Unit</label>
                  <select class="form-control" [(ngModel)]="formSecondaryUnitCode" name="formSecondaryUnitCode">
                    <option [ngValue]="null">None (Single Unit)</option>
                    <option *ngFor="let u of units()" [value]="u.code">{{ u.name }} ({{ u.code }})</option>
                  </select>
                </div>

                <div *ngIf="formSecondaryUnitCode" class="form-group full-width">
                  <label class="form-label">Conversion Factor (How many {{ formBaseUnitCode }} in 1 {{ formSecondaryUnitCode }}?) *</label>
                  <input
                    type="number"
                    step="0.0001"
                    class="form-control"
                    placeholder="e.g. 25.0000"
                    [(ngModel)]="formConversionFactor"
                    name="formConversionFactor"
                    required
                  />
                  <small class="form-hint">Example: 1 BAG = 25.0000 KG</small>
                </div>

                <!-- Pricing & Tax -->
                <div class="form-group">
                  <label class="form-label">Purchase Price (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [(ngModel)]="formPurchasePrice"
                    name="formPurchasePrice"
                    required
                  />
                </div>

                <div class="form-group">
                  <label class="form-label">Selling Price (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [(ngModel)]="formSellingPrice"
                    name="formSellingPrice"
                    required
                  />
                </div>

                <div class="form-group">
                  <label class="form-label">GST Rate %</label>
                  <input
                    type="number"
                    step="0.01"
                    class="form-control"
                    [(ngModel)]="formGstRatePercent"
                    name="formGstRatePercent"
                  />
                </div>

                <div class="form-group checkbox-group">
                  <label class="checkbox-label">
                    <input type="checkbox" [(ngModel)]="formAllowNegativeStock" name="formAllowNegativeStock" />
                    <span>Allow Negative Stock</span>
                  </label>
                </div>
              </div>

              <!-- Plastic Trading Attributes Section -->
              <div class="attributes-section">
                <h3 class="section-title">Polymer / Plastic Attributes</h3>
                <div class="form-grid">
                  <div class="form-group">
                    <label class="form-label">Polymer Type</label>
                    <input type="text" class="form-control" placeholder="PP, HDPE, LDPE, LLDPE, PVC" [(ngModel)]="attrPolymerType" name="attrPolymerType" />
                  </div>
                  <div class="form-group">
                    <label class="form-label">Grade</label>
                    <input type="text" class="form-control" placeholder="Raffia, Film, Blow, Injection" [(ngModel)]="attrGrade" name="attrGrade" />
                  </div>
                  <div class="form-group">
                    <label class="form-label">MFI / Melt Flow Index (g/10min)</label>
                    <input type="text" class="form-control" placeholder="e.g. 12.0" [(ngModel)]="attrMfi" name="attrMfi" />
                  </div>
                  <div class="form-group">
                    <label class="form-label">Density (g/cm³)</label>
                    <input type="text" class="form-control" placeholder="e.g. 0.952" [(ngModel)]="attrDensity" name="attrDensity" />
                  </div>
                  <div class="form-group">
                    <label class="form-label">Brand / Producer</label>
                    <input type="text" class="form-control" placeholder="Reliance, IOCL, GAIL, HMEL" [(ngModel)]="attrBrand" name="attrBrand" />
                  </div>
                  <div class="form-group">
                    <label class="form-label">Color / Form</label>
                    <input type="text" class="form-control" placeholder="Natural granules, White, Milky" [(ngModel)]="attrColor" name="attrColor" />
                  </div>
                </div>
              </div>
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-outline" (click)="closeModal()">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="isSubmitting()">
                {{ isSubmitting() ? 'Saving...' : (isEditing() ? 'Update Product' : 'Create Product') }}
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

    .filter-toolbar {
      display: flex;
      justify-content: space-between;
      gap: 16px;
      padding: 16px;
      flex-wrap: wrap;
    }

    .search-box {
      position: relative;
      flex: 1;
      min-width: 280px;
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

    .filter-group {
      display: flex;
      gap: 12px;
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

    .product-info {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .product-name {
      font-weight: 600;
    }

    .hsn-pill {
      font-size: 0.6875rem;
      font-family: monospace;
      color: var(--text-dim);
    }

    .category-pill {
      font-size: 0.75rem;
      padding: 3px 8px;
      border-radius: 4px;
      background: rgba(255, 255, 255, 0.05);
      color: var(--text-muted);
    }

    .badge-unit {
      background: rgba(99, 102, 241, 0.15);
      color: #818cf8;
      border: 1px solid rgba(99, 102, 241, 0.3);
    }

    .badge-dual-unit {
      background: rgba(16, 185, 129, 0.15);
      color: #34d399;
      border: 1px solid rgba(16, 185, 129, 0.3);
      font-size: 0.75rem;
      padding: 3px 8px;
      border-radius: 12px;
      font-weight: 600;
    }

    .attribute-badges {
      display: flex;
      flex-wrap: wrap;
      gap: 4px;
      max-width: 220px;
    }

    .attr-pill {
      font-size: 0.6875rem;
      padding: 2px 6px;
      background: rgba(255, 255, 255, 0.06);
      border-radius: 4px;
      color: var(--text-muted);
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

    .checkbox-group {
      display: flex;
      align-items: flex-end;
      padding-bottom: 8px;
    }

    .checkbox-label {
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 0.875rem;
      cursor: pointer;
    }

    .attributes-section {
      margin-top: 24px;
      padding-top: 20px;
      border-top: 1px solid var(--border-color);
    }

    .section-title {
      font-size: 1rem;
      font-weight: 700;
      color: var(--primary);
      margin-bottom: 16px;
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
export class ProductsComponent implements OnInit {
  private readonly masterDataService = inject(MasterDataService);
  private readonly authService = inject(AuthService);

  readonly products = signal<Product[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly units = signal<UnitOfMeasure[]>([]);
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
  selectedCategoryId: string | null = null;
  statusFilter: boolean | null = null;

  // Form Fields
  editingProductId: string | null = null;
  formCode: string = '';
  formName: string = '';
  formDescription: string = '';
  formCategoryId: string | null = null;
  formHsnCode: string = '';
  formBaseUnitCode: string = 'KG';
  formSecondaryUnitCode: string | null = null;
  formConversionFactor: number | null = null;
  formPurchasePrice: number = 0;
  formSellingPrice: number = 0;
  formGstRatePercent: number = 18.00;
  formAllowNegativeStock: boolean = false;

  // Polymer Attributes
  attrPolymerType: string = '';
  attrGrade: string = '';
  attrMfi: string = '';
  attrDensity: string = '';
  attrBrand: string = '';
  attrColor: string = '';

  readonly canManage = () => this.authService.hasPermission('PRODUCT_MANAGE');

  ngOnInit(): void {
    this.loadLookups();
    this.loadProducts();
  }

  loadLookups(): void {
    this.masterDataService.getCategories(1, 100).subscribe({
      next: res => { if (res.success) this.categories.set(res.data); }
    });
    this.masterDataService.getUnits().subscribe({
      next: res => { if (res.success) this.units.set(res.data); }
    });
  }

  loadProducts(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.masterDataService.getProducts(
      this.searchQuery,
      this.selectedCategoryId || undefined,
      undefined,
      this.statusFilter !== null ? this.statusFilter : undefined,
      this.page(),
      this.pageSize
    ).subscribe({
      next: res => {
        this.isLoading.set(false);
        if (res.success) {
          this.products.set(res.data);
          this.totalCount.set(res.meta?.totalCount || res.data.length);
        } else {
          this.errorMessage.set(res.errors[0]?.message || 'Failed to load products');
        }
      },
      error: err => {
        this.isLoading.set(false);
        this.errorMessage.set(err.error?.errors?.[0]?.message || 'Server error loading catalog');
      }
    });
  }

  onSearchChange(): void {
    this.page.set(1);
    this.loadProducts();
  }

  setPage(newPage: number): void {
    this.page.set(newPage);
    this.loadProducts();
  }

  parseAttributes(json: string): { key: string; value: string }[] {
    try {
      if (!json || json === '{}') return [];
      const obj = JSON.parse(json);
      return Object.entries(obj).map(([key, value]) => ({ key, value: String(value) }));
    } catch {
      return [];
    }
  }

  openCreateModal(): void {
    this.isEditing.set(false);
    this.editingProductId = null;
    this.formCode = '';
    this.formName = '';
    this.formDescription = '';
    this.formCategoryId = null;
    this.formHsnCode = '3901';
    this.formBaseUnitCode = 'KG';
    this.formSecondaryUnitCode = 'BAG';
    this.formConversionFactor = 25.0000;
    this.formPurchasePrice = 0;
    this.formSellingPrice = 0;
    this.formGstRatePercent = 18.00;
    this.formAllowNegativeStock = false;
    this.attrPolymerType = 'PP';
    this.attrGrade = 'Raffia';
    this.attrMfi = '';
    this.attrDensity = '';
    this.attrBrand = '';
    this.attrColor = 'Natural';
    this.isModalOpen.set(true);
  }

  openEditModal(p: Product): void {
    this.isEditing.set(true);
    this.editingProductId = p.id;
    this.formCode = p.code;
    this.formName = p.name;
    this.formDescription = p.description || '';
    this.formCategoryId = p.categoryId || null;
    this.formHsnCode = p.hsnCode || '';
    this.formBaseUnitCode = p.baseUnitCode;
    this.formSecondaryUnitCode = p.secondaryUnitCode || null;
    this.formConversionFactor = p.conversionFactor || null;
    this.formPurchasePrice = p.purchasePrice;
    this.formSellingPrice = p.sellingPrice;
    this.formGstRatePercent = p.gstRatePercent;
    this.formAllowNegativeStock = p.allowNegativeStock;

    try {
      const attrs = JSON.parse(p.attributesJson || '{}');
      this.attrPolymerType = attrs.polymerType || '';
      this.attrGrade = attrs.grade || '';
      this.attrMfi = attrs.mfi || '';
      this.attrDensity = attrs.density || '';
      this.attrBrand = attrs.brand || '';
      this.attrColor = attrs.color || '';
    } catch {
      this.attrPolymerType = '';
    }

    this.isModalOpen.set(true);
  }

  closeModal(): void {
    this.isModalOpen.set(false);
  }

  buildAttributesJson(): string {
    const obj: Record<string, string> = {};
    if (this.attrPolymerType) obj['polymerType'] = this.attrPolymerType;
    if (this.attrGrade) obj['grade'] = this.attrGrade;
    if (this.attrMfi) obj['mfi'] = this.attrMfi;
    if (this.attrDensity) obj['density'] = this.attrDensity;
    if (this.attrBrand) obj['brand'] = this.attrBrand;
    if (this.attrColor) obj['color'] = this.attrColor;
    return JSON.stringify(obj);
  }

  saveProduct(): void {
    this.isSubmitting.set(true);
    const attributesJson = this.buildAttributesJson();

    if (this.isEditing() && this.editingProductId) {
      const req: UpdateProductRequest = {
        name: this.formName,
        description: this.formDescription || undefined,
        categoryId: this.formCategoryId || undefined,
        hsnCode: this.formHsnCode || undefined,
        secondaryUnitCode: this.formSecondaryUnitCode || undefined,
        conversionFactor: this.formConversionFactor || undefined,
        gstRatePercent: this.formGstRatePercent,
        allowNegativeStock: this.formAllowNegativeStock,
        attributesJson
      };

      this.masterDataService.updateProduct(this.editingProductId, req).subscribe({
        next: res => {
          this.isSubmitting.set(false);
          if (res.success) {
            this.closeModal();
            this.loadProducts();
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
      const req: CreateProductRequest = {
        code: this.formCode,
        name: this.formName,
        baseUnitCode: this.formBaseUnitCode,
        purchasePrice: this.formPurchasePrice,
        sellingPrice: this.formSellingPrice,
        currencyCode: 'INR',
        description: this.formDescription || undefined,
        categoryId: this.formCategoryId || undefined,
        hsnCode: this.formHsnCode || undefined,
        secondaryUnitCode: this.formSecondaryUnitCode || undefined,
        conversionFactor: this.formConversionFactor || undefined,
        gstRatePercent: this.formGstRatePercent,
        allowNegativeStock: this.formAllowNegativeStock,
        attributesJson
      };

      this.masterDataService.createProduct(req).subscribe({
        next: res => {
          this.isSubmitting.set(false);
          if (res.success) {
            this.closeModal();
            this.loadProducts();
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

  toggleStatus(p: Product): void {
    if (!confirm(`Are you sure you want to ${p.isActive ? 'deactivate' : 'activate'} ${p.name}?`)) return;

    this.masterDataService.toggleProductStatus(p.id, !p.isActive).subscribe({
      next: res => {
        if (res.success) this.loadProducts();
      }
    });
  }
}
