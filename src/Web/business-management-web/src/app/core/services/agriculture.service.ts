import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  CropSeasonDto,
  CommodityDto,
  MandiMarketPriceDto,
  WeighbridgeTicketDto,
  HarvestLotDto,
  StorageBinDto,
  StorageEnvironmentalLogDto,
  CreateCropSeasonRequest,
  UpdateCropSeasonRequest,
  CreateCommodityRequest,
  UpdateCommodityRequest,
  RecordMandiPriceRequest,
  CreateWeighbridgeTicketRequest,
  UpdateTareWeightRequest,
  CreateHarvestLotRequest,
  InspectHarvestLotRequest,
  AllocateHarvestLotStorageRequest,
  CreateStorageBinRequest,
  UpdateStorageTargetsRequest,
  LogStorageEnvironmentRequest,
  CommodityCategory,
  LotStatus,
  StorageType
} from '../models/agriculture.models';

@Injectable({
  providedIn: 'root'
})
export class AgricultureService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/agriculture';

  // --- Crop Seasons ---
  getSeasons(activeOnly?: boolean): Observable<ApiResponse<CropSeasonDto[]>> {
    let params = new HttpParams();
    if (activeOnly !== undefined && activeOnly !== null) {
      params = params.set('activeOnly', activeOnly.toString());
    }
    return this.http.get<ApiResponse<CropSeasonDto[]>>(`${this.baseUrl}/seasons`, { params });
  }

  getSeason(id: string): Observable<ApiResponse<CropSeasonDto>> {
    return this.http.get<ApiResponse<CropSeasonDto>>(`${this.baseUrl}/seasons/${id}`);
  }

  createSeason(request: CreateCropSeasonRequest): Observable<ApiResponse<CropSeasonDto>> {
    return this.http.post<ApiResponse<CropSeasonDto>>(`${this.baseUrl}/seasons`, request);
  }

  updateSeason(id: string, request: UpdateCropSeasonRequest): Observable<ApiResponse<CropSeasonDto>> {
    return this.http.put<ApiResponse<CropSeasonDto>>(`${this.baseUrl}/seasons/${id}`, request);
  }

  setSeasonActive(id: string, isActive: boolean): Observable<ApiResponse<CropSeasonDto>> {
    return this.http.post<ApiResponse<CropSeasonDto>>(`${this.baseUrl}/seasons/${id}/status?isActive=${isActive}`, {});
  }

  // --- Commodities ---
  getCommodities(category?: CommodityCategory): Observable<ApiResponse<CommodityDto[]>> {
    let params = new HttpParams();
    if (category !== undefined && category !== null) {
      params = params.set('category', category.toString());
    }
    return this.http.get<ApiResponse<CommodityDto[]>>(`${this.baseUrl}/commodities`, { params });
  }

  getCommodity(id: string): Observable<ApiResponse<CommodityDto>> {
    return this.http.get<ApiResponse<CommodityDto>>(`${this.baseUrl}/commodities/${id}`);
  }

  createCommodity(request: CreateCommodityRequest): Observable<ApiResponse<CommodityDto>> {
    return this.http.post<ApiResponse<CommodityDto>>(`${this.baseUrl}/commodities`, request);
  }

  updateCommodity(id: string, request: UpdateCommodityRequest): Observable<ApiResponse<CommodityDto>> {
    return this.http.put<ApiResponse<CommodityDto>>(`${this.baseUrl}/commodities/${id}`, request);
  }

  // --- Mandi Market Prices ---
  getMandiPrices(commodityId?: string, date?: string): Observable<ApiResponse<MandiMarketPriceDto[]>> {
    let params = new HttpParams();
    if (commodityId) {
      params = params.set('commodityId', commodityId);
    }
    if (date) {
      params = params.set('date', date);
    }
    return this.http.get<ApiResponse<MandiMarketPriceDto[]>>(`${this.baseUrl}/mandi-prices`, { params });
  }

  recordMandiPrice(request: RecordMandiPriceRequest): Observable<ApiResponse<MandiMarketPriceDto>> {
    return this.http.post<ApiResponse<MandiMarketPriceDto>>(`${this.baseUrl}/mandi-prices`, request);
  }

  // --- Weighbridge Tickets ---
  getWeighbridgeTickets(): Observable<ApiResponse<WeighbridgeTicketDto[]>> {
    return this.http.get<ApiResponse<WeighbridgeTicketDto[]>>(`${this.baseUrl}/weighbridge-tickets`);
  }

  getWeighbridgeTicket(id: string): Observable<ApiResponse<WeighbridgeTicketDto>> {
    return this.http.get<ApiResponse<WeighbridgeTicketDto>>(`${this.baseUrl}/weighbridge-tickets/${id}`);
  }

  createWeighbridgeTicket(request: CreateWeighbridgeTicketRequest): Observable<ApiResponse<WeighbridgeTicketDto>> {
    return this.http.post<ApiResponse<WeighbridgeTicketDto>>(`${this.baseUrl}/weighbridge-tickets`, request);
  }

  updateTareWeight(id: string, request: UpdateTareWeightRequest): Observable<ApiResponse<WeighbridgeTicketDto>> {
    return this.http.put<ApiResponse<WeighbridgeTicketDto>>(`${this.baseUrl}/weighbridge-tickets/${id}/tare`, request);
  }

  // --- Harvest Lots ---
  getHarvestLots(status?: LotStatus, seasonId?: string, commodityId?: string): Observable<ApiResponse<HarvestLotDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) {
      params = params.set('status', status.toString());
    }
    if (seasonId) {
      params = params.set('seasonId', seasonId);
    }
    if (commodityId) {
      params = params.set('commodityId', commodityId);
    }
    return this.http.get<ApiResponse<HarvestLotDto[]>>(`${this.baseUrl}/harvest-lots`, { params });
  }

  getHarvestLot(id: string): Observable<ApiResponse<HarvestLotDto>> {
    return this.http.get<ApiResponse<HarvestLotDto>>(`${this.baseUrl}/harvest-lots/${id}`);
  }

  createHarvestLot(request: CreateHarvestLotRequest): Observable<ApiResponse<HarvestLotDto>> {
    return this.http.post<ApiResponse<HarvestLotDto>>(`${this.baseUrl}/harvest-lots`, request);
  }

  inspectLotQuality(id: string, request: InspectHarvestLotRequest): Observable<ApiResponse<HarvestLotDto>> {
    return this.http.put<ApiResponse<HarvestLotDto>>(`${this.baseUrl}/harvest-lots/${id}/inspect`, request);
  }

  allocateStorage(id: string, request: AllocateHarvestLotStorageRequest): Observable<ApiResponse<HarvestLotDto>> {
    return this.http.post<ApiResponse<HarvestLotDto>>(`${this.baseUrl}/harvest-lots/${id}/allocate`, request);
  }

  markLotProcessed(id: string): Observable<ApiResponse<HarvestLotDto>> {
    return this.http.post<ApiResponse<HarvestLotDto>>(`${this.baseUrl}/harvest-lots/${id}/process`, {});
  }

  markLotDispatched(id: string): Observable<ApiResponse<HarvestLotDto>> {
    return this.http.post<ApiResponse<HarvestLotDto>>(`${this.baseUrl}/harvest-lots/${id}/dispatch`, {});
  }

  // --- Storage Bins ---
  getStorageBins(type?: StorageType, operationalOnly?: boolean): Observable<ApiResponse<StorageBinDto[]>> {
    let params = new HttpParams();
    if (type !== undefined && type !== null) {
      params = params.set('type', type.toString());
    }
    if (operationalOnly !== undefined && operationalOnly !== null) {
      params = params.set('operationalOnly', operationalOnly.toString());
    }
    return this.http.get<ApiResponse<StorageBinDto[]>>(`${this.baseUrl}/storage-bins`, { params });
  }

  getStorageBin(id: string): Observable<ApiResponse<StorageBinDto>> {
    return this.http.get<ApiResponse<StorageBinDto>>(`${this.baseUrl}/storage-bins/${id}`);
  }

  createStorageBin(request: CreateStorageBinRequest): Observable<ApiResponse<StorageBinDto>> {
    return this.http.post<ApiResponse<StorageBinDto>>(`${this.baseUrl}/storage-bins`, request);
  }

  updateTargets(id: string, request: UpdateStorageTargetsRequest): Observable<ApiResponse<StorageBinDto>> {
    return this.http.put<ApiResponse<StorageBinDto>>(`${this.baseUrl}/storage-bins/${id}/targets`, request);
  }

  setStorageBinStatus(id: string, isOperational: boolean): Observable<ApiResponse<StorageBinDto>> {
    return this.http.post<ApiResponse<StorageBinDto>>(`${this.baseUrl}/storage-bins/${id}/status?isOperational=${isOperational}`, {});
  }

  // --- Environmental Logs ---
  getEnvironmentalLogs(binId?: string): Observable<ApiResponse<StorageEnvironmentalLogDto[]>> {
    let params = new HttpParams();
    if (binId) {
      params = params.set('binId', binId);
    }
    return this.http.get<ApiResponse<StorageEnvironmentalLogDto[]>>(`${this.baseUrl}/environmental-logs`, { params });
  }

  logEnvironment(request: LogStorageEnvironmentRequest): Observable<ApiResponse<StorageEnvironmentalLogDto>> {
    return this.http.post<ApiResponse<StorageEnvironmentalLogDto>>(`${this.baseUrl}/environmental-logs`, request);
  }
}
