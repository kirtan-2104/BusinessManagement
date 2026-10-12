export interface Product {
  id: string;
  code: string;
  name: string;
  description?: string;
  categoryId?: string;
  categoryName?: string;
  hsnCode?: string;
  baseUnitCode: string;
  secondaryUnitCode?: string;
  conversionFactor?: number;
  purchasePrice: number;
  purchaseCurrency: string;
  sellingPrice: number;
  sellingCurrency: string;
  gstRatePercent: number;
  allowNegativeStock: boolean;
  isActive: boolean;
  attributesJson: string;
  createdAt: string;
}

export interface CreateProductRequest {
  code: string;
  name: string;
  baseUnitCode: string;
  purchasePrice: number;
  sellingPrice: number;
  currencyCode: string;
  description?: string;
  categoryId?: string;
  hsnCode?: string;
  secondaryUnitCode?: string;
  conversionFactor?: number;
  gstRatePercent: number;
  allowNegativeStock: boolean;
  attributesJson?: string;
}

export interface UpdateProductRequest {
  name: string;
  description?: string;
  categoryId?: string;
  hsnCode?: string;
  secondaryUnitCode?: string;
  conversionFactor?: number;
  gstRatePercent: number;
  allowNegativeStock: boolean;
  attributesJson?: string;
}

export interface UpdatePricingRequest {
  purchasePrice: number;
  sellingPrice: number;
  currencyCode?: string;
}

export interface UnitConversionResult {
  baseQuantity: number;
  baseUnitCode: string;
  convertedQuantity?: number;
  targetUnitCode?: string;
}

export interface Category {
  id: string;
  code: string;
  name: string;
  parentId?: string;
  parentName?: string;
  isActive: boolean;
  subCategoryCount: number;
  productCount: number;
}

export interface CategoryTree {
  id: string;
  code: string;
  name: string;
  parentId?: string;
  isActive: boolean;
  children: CategoryTree[];
}

export interface CreateCategoryRequest {
  code: string;
  name: string;
  parentId?: string;
}

export interface UpdateCategoryRequest {
  name: string;
  parentId?: string;
}

export interface UnitOfMeasure {
  id: string;
  code: string;
  name: string;
  symbol: string;
  isBaseUnit: boolean;
  isActive: boolean;
}

export interface CreateUnitRequest {
  code: string;
  name: string;
  symbol: string;
  isBaseUnit?: boolean;
}

export interface UpdateUnitRequest {
  name: string;
  symbol: string;
  isBaseUnit?: boolean;
}

export enum PartyType {
  Customer = 1,
  Supplier = 2,
  Both = 3
}

export interface Party {
  id: string;
  code: string;
  name: string;
  partyType: PartyType;
  gstNumber?: string;
  panNumber?: string;
  email?: string;
  phone?: string;
  contactPerson?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  country: string;
  creditLimit: number;
  creditLimitCurrency: string;
  creditDays: number;
  isActive: boolean;
  createdAt: string;
}

export interface PartyDetail extends Party {
  billingAddress?: string;
  shippingAddress?: string;
  postalCode?: string;
  createdBy: string;
}

export interface CreatePartyRequest {
  code: string;
  name: string;
  partyType: PartyType;
  gstNumber?: string;
  panNumber?: string;
  email?: string;
  phone?: string;
  contactPerson?: string;
  billingAddress?: string;
  shippingAddress?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  postalCode?: string;
  country: string;
  creditLimit: number;
  creditDays: number;
  currencyCode: string;
}

export interface UpdatePartyRequest {
  name: string;
  partyType: PartyType;
  gstNumber?: string;
  panNumber?: string;
  email?: string;
  phone?: string;
  contactPerson?: string;
  billingAddress?: string;
  shippingAddress?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  postalCode?: string;
  country: string;
}

export interface Branch {
  id: string;
  code: string;
  name: string;
  gstNumber?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  postalCode?: string;
  country: string;
  phone?: string;
  isActive: boolean;
  warehouseCount: number;
}

export interface CreateBranchRequest {
  code: string;
  name: string;
  gstNumber?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  postalCode?: string;
  country: string;
  phone?: string;
}

export interface Warehouse {
  id: string;
  branchId: string;
  branchName: string;
  code: string;
  name: string;
  address?: string;
  isActive: boolean;
}

export interface CreateWarehouseRequest {
  branchId: string;
  code: string;
  name: string;
  address?: string;
}
