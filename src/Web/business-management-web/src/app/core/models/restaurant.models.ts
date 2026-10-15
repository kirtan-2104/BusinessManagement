export enum DiningSectionType {
  Indoor = 1,
  Outdoor = 2,
  Rooftop = 3,
  Bar = 4,
  PrivateDining = 5,
  DeliveryCounter = 6
}

export enum TableStatus {
  Available = 1,
  Reserved = 2,
  Occupied = 3,
  BillRequested = 4,
  CleaningRequired = 5
}

export enum OrderType {
  DineIn = 1,
  Takeaway = 2,
  Delivery = 3
}

export enum RestaurantOrderStatus {
  Open = 1,
  KitchenSent = 2,
  ReadyForBilling = 3,
  Billed = 4,
  Paid = 5,
  Cancelled = 6
}

export enum KotStatus {
  Placed = 1,
  InPreparation = 2,
  Ready = 3,
  Served = 4,
  Cancelled = 5
}

export enum PreparationStation {
  HotKitchen = 1,
  ColdPantry = 2,
  Bar = 3,
  Bakery = 4,
  DessertStation = 5
}

export enum SplitType {
  SplitEqually = 1,
  SplitByItems = 2
}

export interface DiningTable {
  id: string;
  sectionName: string;
  tableNumber: string;
  seatingCapacity: number;
  status: TableStatus;
  currentOrderId?: string;
  positionX: number;
  positionY: number;
  notes?: string;
}

export interface CreateTableRequest {
  sectionName: string;
  tableNumber: string;
  seatingCapacity: number;
  positionX?: number;
  positionY?: number;
  notes?: string;
}

export interface UpdateTableRequest {
  sectionName: string;
  tableNumber: string;
  seatingCapacity: number;
  notes?: string;
}

export interface UpdateTablePositionRequest {
  positionX: number;
  positionY: number;
}

export interface MenuItemRecipe {
  id: string;
  menuItemId: string;
  inventoryProductId: string;
  ingredientName: string;
  quantityRequired: number;
  unitOfMeasure: string;
  estimatedCostPerUnit: number;
}

export interface CreateMenuItemRecipeRequest {
  inventoryProductId: string;
  ingredientName: string;
  quantityRequired: number;
  unitOfMeasure: string;
  estimatedCostPerUnit: number;
}

export interface MenuItem {
  id: string;
  itemCode: string;
  name: string;
  description?: string;
  category: string;
  sellingPrice: number;
  taxRatePercent: number;
  preparationStation: PreparationStation;
  preparationTimeMinutes: number;
  allergenInfo?: string;
  isAvailable: boolean;
  calculatedFoodCost: number;
  foodCostPercentage: number;
  recipes: MenuItemRecipe[];
}

export interface CreateMenuItemRequest {
  itemCode: string;
  name: string;
  category: string;
  sellingPrice: number;
  taxRatePercent?: number;
  preparationStation?: PreparationStation;
  preparationTimeMinutes?: number;
  allergenInfo?: string;
  description?: string;
  recipes?: CreateMenuItemRecipeRequest[];
}

export interface UpdateMenuItemRequest {
  name: string;
  category: string;
  sellingPrice: number;
  taxRatePercent: number;
  preparationStation: PreparationStation;
  preparationTimeMinutes: number;
  allergenInfo?: string;
  description?: string;
}

export interface RestaurantOrderItem {
  id: string;
  orderId: string;
  menuItemId: string;
  itemName: string;
  quantity: number;
  unitPrice: number;
  taxRatePercent: number;
  taxAmount: number;
  totalPrice: number;
  specialInstructions?: string;
  preparationStation: PreparationStation;
  isFiredToKitchen: boolean;
  kotId?: string;
}

export interface KotItem {
  id: string;
  kotId: string;
  menuItemId: string;
  itemName: string;
  quantity: number;
  specialInstructions?: string;
}

export interface KitchenOrderTicket {
  id: string;
  kotNumber: string;
  orderId: string;
  tableNumber: string;
  station: PreparationStation;
  status: KotStatus;
  firedAt: string;
  preparationStartedAt?: string;
  readyAt?: string;
  servedAt?: string;
  elapsedMinutes: number;
  notes?: string;
  items: KotItem[];
}

export interface RestaurantOrder {
  id: string;
  orderNumber: string;
  orderType: OrderType;
  tableId?: string;
  tableNumber?: string;
  guestCount: number;
  serverUserId: string;
  serverUserName: string;
  status: RestaurantOrderStatus;
  placedAt: string;
  closedAt?: string;
  subTotal: number;
  taxTotal: number;
  discountPercent: number;
  discountAmount: number;
  serviceChargePercent: number;
  serviceChargeAmount: number;
  tipAmount: number;
  grandTotal: number;
  customerName?: string;
  customerPhone?: string;
  notes?: string;
  salesInvoiceId?: string;
  items: RestaurantOrderItem[];
  kots: KitchenOrderTicket[];
}

export interface CreateRestaurantOrderRequest {
  orderType: OrderType;
  tableId?: string;
  guestCount?: number;
  customerName?: string;
  customerPhone?: string;
  notes?: string;
}

export interface AddOrderItemRequest {
  menuItemId: string;
  quantity: number;
  specialInstructions?: string;
}

export interface UpdateOrderItemQuantityRequest {
  quantity: number;
}

export interface SettleOrderRequest {
  paymentMethod?: string;
  discountPercent?: number;
  discountAmount?: number;
  serviceChargePercent?: number;
  tipAmount?: number;
  notes?: string;
}

export interface SplitItemSelection {
  splitIndex: number;
  orderItemIds: string[];
}

export interface SplitBillRequest {
  splitType: SplitType;
  splitEvenGuestCount?: number;
  itemSplits?: SplitItemSelection[];
}

export interface SplitShare {
  shareIndex: number;
  subTotal: number;
  taxAmount: number;
  serviceChargeAmount: number;
  tipAmount: number;
  totalAmount: number;
  itemSummaries: string[];
}

export interface SplitBillResult {
  orderId: string;
  orderNumber: string;
  splitType: SplitType;
  shares: SplitShare[];
}
