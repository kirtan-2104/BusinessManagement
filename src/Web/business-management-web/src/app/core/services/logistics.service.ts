import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  VehicleDto,
  DriverDto,
  ConsignmentDto,
  TripStopDto,
  TripDto,
  FreightInvoiceDto,
  FuelLogDto,
  FleetMaintenanceRecordDto,
  CreateVehicleRequest,
  UpdateVehicleRequest,
  CreateDriverRequest,
  UpdateDriverRequest,
  CreateConsignmentRequest,
  CreateTripRequest,
  CreateTripStopRequest,
  DispatchTripRequest,
  RecordProofOfDeliveryRequest,
  CompleteTripRequest,
  CreateFreightInvoiceRequest,
  LogFuelRequest,
  LogFleetMaintenanceRequest,
  VehicleStatus,
  VehicleType,
  DriverStatus,
  TripStatus
} from '../models/logistics.models';

@Injectable({
  providedIn: 'root'
})
export class LogisticsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/logistics';

  // --- Vehicles ---
  getVehicles(status?: VehicleStatus, type?: VehicleType): Observable<ApiResponse<VehicleDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) {
      params = params.set('status', status.toString());
    }
    if (type !== undefined && type !== null) {
      params = params.set('type', type.toString());
    }
    return this.http.get<ApiResponse<VehicleDto[]>>(`${this.baseUrl}/vehicles`, { params });
  }

  getVehicle(id: string): Observable<ApiResponse<VehicleDto>> {
    return this.http.get<ApiResponse<VehicleDto>>(`${this.baseUrl}/vehicles/${id}`);
  }

  createVehicle(request: CreateVehicleRequest): Observable<ApiResponse<VehicleDto>> {
    return this.http.post<ApiResponse<VehicleDto>>(`${this.baseUrl}/vehicles`, request);
  }

  updateVehicle(id: string, request: UpdateVehicleRequest): Observable<ApiResponse<VehicleDto>> {
    return this.http.put<ApiResponse<VehicleDto>>(`${this.baseUrl}/vehicles/${id}`, request);
  }

  setVehicleStatus(id: string, status: VehicleStatus): Observable<ApiResponse<VehicleDto>> {
    return this.http.post<ApiResponse<VehicleDto>>(`${this.baseUrl}/vehicles/${id}/status?status=${status}`, {});
  }

  // --- Drivers ---
  getDrivers(status?: DriverStatus): Observable<ApiResponse<DriverDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) {
      params = params.set('status', status.toString());
    }
    return this.http.get<ApiResponse<DriverDto[]>>(`${this.baseUrl}/drivers`, { params });
  }

  getDriver(id: string): Observable<ApiResponse<DriverDto>> {
    return this.http.get<ApiResponse<DriverDto>>(`${this.baseUrl}/drivers/${id}`);
  }

  createDriver(request: CreateDriverRequest): Observable<ApiResponse<DriverDto>> {
    return this.http.post<ApiResponse<DriverDto>>(`${this.baseUrl}/drivers`, request);
  }

  updateDriver(id: string, request: UpdateDriverRequest): Observable<ApiResponse<DriverDto>> {
    return this.http.put<ApiResponse<DriverDto>>(`${this.baseUrl}/drivers/${id}`, request);
  }

  setDriverStatus(id: string, status: DriverStatus): Observable<ApiResponse<DriverDto>> {
    return this.http.post<ApiResponse<DriverDto>>(`${this.baseUrl}/drivers/${id}/status?status=${status}`, {});
  }

  // --- Consignments ---
  getConsignments(deliveredOnly?: boolean): Observable<ApiResponse<ConsignmentDto[]>> {
    let params = new HttpParams();
    if (deliveredOnly !== undefined && deliveredOnly !== null) {
      params = params.set('deliveredOnly', deliveredOnly.toString());
    }
    return this.http.get<ApiResponse<ConsignmentDto[]>>(`${this.baseUrl}/consignments`, { params });
  }

  createConsignment(request: CreateConsignmentRequest): Observable<ApiResponse<ConsignmentDto>> {
    return this.http.post<ApiResponse<ConsignmentDto>>(`${this.baseUrl}/consignments`, request);
  }

  // --- Trips ---
  getTrips(status?: TripStatus, vehicleId?: string, driverId?: string): Observable<ApiResponse<TripDto[]>> {
    let params = new HttpParams();
    if (status !== undefined && status !== null) {
      params = params.set('status', status.toString());
    }
    if (vehicleId) {
      params = params.set('vehicleId', vehicleId);
    }
    if (driverId) {
      params = params.set('driverId', driverId);
    }
    return this.http.get<ApiResponse<TripDto[]>>(`${this.baseUrl}/trips`, { params });
  }

  getTrip(id: string): Observable<ApiResponse<TripDto>> {
    return this.http.get<ApiResponse<TripDto>>(`${this.baseUrl}/trips/${id}`);
  }

  createTrip(request: CreateTripRequest): Observable<ApiResponse<TripDto>> {
    return this.http.post<ApiResponse<TripDto>>(`${this.baseUrl}/trips`, request);
  }

  addTripStop(tripId: string, request: CreateTripStopRequest): Observable<ApiResponse<TripStopDto>> {
    return this.http.post<ApiResponse<TripStopDto>>(`${this.baseUrl}/trips/${tripId}/stops`, request);
  }

  dispatchTrip(id: string, request: DispatchTripRequest): Observable<ApiResponse<TripDto>> {
    return this.http.post<ApiResponse<TripDto>>(`${this.baseUrl}/trips/${id}/dispatch`, request);
  }

  recordPod(id: string, request: RecordProofOfDeliveryRequest): Observable<ApiResponse<TripDto>> {
    return this.http.post<ApiResponse<TripDto>>(`${this.baseUrl}/trips/${id}/pod`, request);
  }

  completeTrip(id: string, request: CompleteTripRequest): Observable<ApiResponse<TripDto>> {
    return this.http.post<ApiResponse<TripDto>>(`${this.baseUrl}/trips/${id}/complete`, request);
  }

  cancelTrip(id: string, reason: string): Observable<ApiResponse<TripDto>> {
    return this.http.post<ApiResponse<TripDto>>(`${this.baseUrl}/trips/${id}/cancel?reason=${encodeURIComponent(reason)}`, {});
  }

  // --- Freight Billing ---
  getFreightInvoices(tripId?: string): Observable<ApiResponse<FreightInvoiceDto[]>> {
    let params = new HttpParams();
    if (tripId) {
      params = params.set('tripId', tripId);
    }
    return this.http.get<ApiResponse<FreightInvoiceDto[]>>(`${this.baseUrl}/freight-invoices`, { params });
  }

  createFreightInvoice(request: CreateFreightInvoiceRequest): Observable<ApiResponse<FreightInvoiceDto>> {
    return this.http.post<ApiResponse<FreightInvoiceDto>>(`${this.baseUrl}/freight-invoices`, request);
  }

  // --- Fuel Logs ---
  getFuelLogs(vehicleId?: string, tripId?: string): Observable<ApiResponse<FuelLogDto[]>> {
    let params = new HttpParams();
    if (vehicleId) {
      params = params.set('vehicleId', vehicleId);
    }
    if (tripId) {
      params = params.set('tripId', tripId);
    }
    return this.http.get<ApiResponse<FuelLogDto[]>>(`${this.baseUrl}/fuel-logs`, { params });
  }

  logFuel(request: LogFuelRequest): Observable<ApiResponse<FuelLogDto>> {
    return this.http.post<ApiResponse<FuelLogDto>>(`${this.baseUrl}/fuel-logs`, request);
  }

  // --- Fleet Maintenance ---
  getMaintenanceRecords(vehicleId?: string): Observable<ApiResponse<FleetMaintenanceRecordDto[]>> {
    let params = new HttpParams();
    if (vehicleId) {
      params = params.set('vehicleId', vehicleId);
    }
    return this.http.get<ApiResponse<FleetMaintenanceRecordDto[]>>(`${this.baseUrl}/maintenance-records`, { params });
  }

  logMaintenance(request: LogFleetMaintenanceRequest): Observable<ApiResponse<FleetMaintenanceRecordDto>> {
    return this.http.post<ApiResponse<FleetMaintenanceRecordDto>>(`${this.baseUrl}/maintenance-records`, request);
  }
}
