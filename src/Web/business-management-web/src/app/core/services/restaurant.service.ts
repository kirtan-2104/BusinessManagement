import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  DiningTable,
  CreateTableRequest,
  UpdateTableRequest,
  UpdateTablePositionRequest,
  MenuItem,
  CreateMenuItemRequest,
  UpdateMenuItemRequest,
  CreateMenuItemRecipeRequest,
  RestaurantOrder,
  CreateRestaurantOrderRequest,
  AddOrderItemRequest,
  SettleOrderRequest,
  SplitBillRequest,
  SplitBillResult,
  KitchenOrderTicket,
  TableStatus,
  RestaurantOrderStatus,
  PreparationStation,
  KotStatus
} from '../models/restaurant.models';

@Injectable({
  providedIn: 'root'
})
export class RestaurantService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/restaurant';

  // --- Tables ---
  getTables(section?: string, status?: TableStatus): Observable<ApiResponse<DiningTable[]>> {
    let params = new HttpParams();
    if (section) params = params.set('section', section);
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<DiningTable[]>>(`${this.baseUrl}/tables`, { params });
  }

  getTable(id: string): Observable<ApiResponse<DiningTable>> {
    return this.http.get<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}`);
  }

  createTable(request: CreateTableRequest): Observable<ApiResponse<DiningTable>> {
    return this.http.post<ApiResponse<DiningTable>>(`${this.baseUrl}/tables`, request);
  }

  updateTable(id: string, request: UpdateTableRequest): Observable<ApiResponse<DiningTable>> {
    return this.http.put<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}`, request);
  }

  updateTablePosition(id: string, request: UpdateTablePositionRequest): Observable<ApiResponse<DiningTable>> {
    return this.http.put<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}/position`, request);
  }

  occupyTable(id: string, orderId: string): Observable<ApiResponse<DiningTable>> {
    return this.http.post<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}/occupy?orderId=${orderId}`, {});
  }

  transferTable(id: string, targetTableId: string): Observable<ApiResponse<DiningTable>> {
    return this.http.post<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}/transfer?targetTableId=${targetTableId}`, {});
  }

  vacateTable(id: string): Observable<ApiResponse<DiningTable>> {
    return this.http.post<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}/vacate`, {});
  }

  markCleaningDone(id: string): Observable<ApiResponse<DiningTable>> {
    return this.http.post<ApiResponse<DiningTable>>(`${this.baseUrl}/tables/${id}/cleaned`, {});
  }

  // --- Menu & Recipes ---
  getMenu(category?: string, activeOnly?: boolean): Observable<ApiResponse<MenuItem[]>> {
    let params = new HttpParams();
    if (category) params = params.set('category', category);
    if (activeOnly !== undefined && activeOnly !== null) params = params.set('activeOnly', activeOnly.toString());
    return this.http.get<ApiResponse<MenuItem[]>>(`${this.baseUrl}/menu`, { params });
  }

  getMenuItem(id: string): Observable<ApiResponse<MenuItem>> {
    return this.http.get<ApiResponse<MenuItem>>(`${this.baseUrl}/menu/${id}`);
  }

  createMenuItem(request: CreateMenuItemRequest): Observable<ApiResponse<MenuItem>> {
    return this.http.post<ApiResponse<MenuItem>>(`${this.baseUrl}/menu`, request);
  }

  updateMenuItem(id: string, request: UpdateMenuItemRequest): Observable<ApiResponse<MenuItem>> {
    return this.http.put<ApiResponse<MenuItem>>(`${this.baseUrl}/menu/${id}`, request);
  }

  addOrUpdateRecipe(id: string, request: CreateMenuItemRecipeRequest): Observable<ApiResponse<MenuItem>> {
    return this.http.post<ApiResponse<MenuItem>>(`${this.baseUrl}/menu/${id}/recipe`, request);
  }

  removeRecipe(id: string, recipeId: string): Observable<ApiResponse<MenuItem>> {
    return this.http.delete<ApiResponse<MenuItem>>(`${this.baseUrl}/menu/${id}/recipe/${recipeId}`);
  }

  toggleAvailability(id: string): Observable<ApiResponse<MenuItem>> {
    return this.http.post<ApiResponse<MenuItem>>(`${this.baseUrl}/menu/${id}/toggle-availability`, {});
  }

  // --- Orders ---
  getOrders(status?: RestaurantOrderStatus, tableId?: string): Observable<ApiResponse<RestaurantOrder[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    if (tableId) params = params.set('tableId', tableId);
    return this.http.get<ApiResponse<RestaurantOrder[]>>(`${this.baseUrl}/orders`, { params });
  }

  getOrder(id: string): Observable<ApiResponse<RestaurantOrder>> {
    return this.http.get<ApiResponse<RestaurantOrder>>(`${this.baseUrl}/orders/${id}`);
  }

  createOrder(request: CreateRestaurantOrderRequest): Observable<ApiResponse<RestaurantOrder>> {
    return this.http.post<ApiResponse<RestaurantOrder>>(`${this.baseUrl}/orders`, request);
  }

  addItem(orderId: string, request: AddOrderItemRequest): Observable<ApiResponse<RestaurantOrder>> {
    return this.http.post<ApiResponse<RestaurantOrder>>(`${this.baseUrl}/orders/${orderId}/items`, request);
  }

  updateItemQuantity(orderId: string, itemId: string, quantity: number): Observable<ApiResponse<RestaurantOrder>> {
    return this.http.put<ApiResponse<RestaurantOrder>>(`${this.baseUrl}/orders/${orderId}/items/${itemId}`, { quantity });
  }

  removeItem(orderId: string, itemId: string): Observable<ApiResponse<RestaurantOrder>> {
    return this.http.delete<ApiResponse<RestaurantOrder>>(`${this.baseUrl}/orders/${orderId}/items/${itemId}`);
  }

  fireKot(orderId: string): Observable<ApiResponse<KitchenOrderTicket[]>> {
    return this.http.post<ApiResponse<KitchenOrderTicket[]>>(`${this.baseUrl}/orders/${orderId}/fire-kot`, {});
  }

  settleOrder(orderId: string, request: SettleOrderRequest): Observable<ApiResponse<RestaurantOrder>> {
    return this.http.post<ApiResponse<RestaurantOrder>>(`${this.baseUrl}/orders/${orderId}/settle`, request);
  }

  splitBill(orderId: string, request: SplitBillRequest): Observable<ApiResponse<SplitBillResult>> {
    return this.http.post<ApiResponse<SplitBillResult>>(`${this.baseUrl}/orders/${orderId}/split-bill`, request);
  }

  // --- Kitchen Display System ---
  getKdsTickets(station?: PreparationStation, status?: KotStatus): Observable<ApiResponse<KitchenOrderTicket[]>> {
    let params = new HttpParams();
    if (station !== undefined && station !== null) params = params.set('station', station.toString());
    if (status !== undefined && status !== null) params = params.set('status', status.toString());
    return this.http.get<ApiResponse<KitchenOrderTicket[]>>(`${this.baseUrl}/kds`, { params });
  }

  updateKotStatus(kotId: string, status: KotStatus): Observable<ApiResponse<KitchenOrderTicket>> {
    return this.http.post<ApiResponse<KitchenOrderTicket>>(`${this.baseUrl}/kds/tickets/${kotId}/status?status=${status}`, {});
  }
}
