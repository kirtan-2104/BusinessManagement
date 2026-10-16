import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  LetterOfCreditDto,
  CreateLetterOfCreditRequest,
  UtilizeLetterOfCreditRequest,
  CancelLetterOfCreditRequest,
  CustomsDeclarationDto,
  CreateCustomsDeclarationRequest,
  PayDutyRequest,
  GrantCustomsClearanceRequest,
  ShippingConsignmentDto,
  CreateShippingConsignmentRequest,
  ShippingContainerDto,
  AddContainerRequest,
  UpdateContainerStatusRequest,
  UpdateConsignmentDepartureRequest,
  UpdateConsignmentArrivalRequest,
  ForexContractDto,
  CreateForexContractRequest,
  RevalueForexContractRequest,
  SettleForexContractRequest
} from '../models/trade.models';

@Injectable({
  providedIn: 'root'
})
export class TradeService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/trade';

  // --- Letters of Credit ---
  getLettersOfCredit(): Observable<ApiResponse<LetterOfCreditDto[]>> {
    return this.http.get<ApiResponse<LetterOfCreditDto[]>>(`${this.baseUrl}/letters-of-credit`);
  }

  getLetterOfCredit(id: string): Observable<ApiResponse<LetterOfCreditDto>> {
    return this.http.get<ApiResponse<LetterOfCreditDto>>(`${this.baseUrl}/letters-of-credit/${id}`);
  }

  createLetterOfCredit(request: CreateLetterOfCreditRequest): Observable<ApiResponse<LetterOfCreditDto>> {
    return this.http.post<ApiResponse<LetterOfCreditDto>>(`${this.baseUrl}/letters-of-credit`, request);
  }

  issueLetterOfCredit(id: string): Observable<ApiResponse<LetterOfCreditDto>> {
    return this.http.post<ApiResponse<LetterOfCreditDto>>(`${this.baseUrl}/letters-of-credit/${id}/issue`, {});
  }

  utilizeLetterOfCredit(id: string, request: UtilizeLetterOfCreditRequest): Observable<ApiResponse<LetterOfCreditDto>> {
    return this.http.post<ApiResponse<LetterOfCreditDto>>(`${this.baseUrl}/letters-of-credit/${id}/utilize`, request);
  }

  settleLetterOfCredit(id: string): Observable<ApiResponse<LetterOfCreditDto>> {
    return this.http.post<ApiResponse<LetterOfCreditDto>>(`${this.baseUrl}/letters-of-credit/${id}/settle`, {});
  }

  cancelLetterOfCredit(id: string, request: CancelLetterOfCreditRequest): Observable<ApiResponse<LetterOfCreditDto>> {
    return this.http.post<ApiResponse<LetterOfCreditDto>>(`${this.baseUrl}/letters-of-credit/${id}/cancel`, request);
  }

  // --- Customs Declarations ---
  getCustomsDeclarations(): Observable<ApiResponse<CustomsDeclarationDto[]>> {
    return this.http.get<ApiResponse<CustomsDeclarationDto[]>>(`${this.baseUrl}/customs-declarations`);
  }

  getCustomsDeclaration(id: string): Observable<ApiResponse<CustomsDeclarationDto>> {
    return this.http.get<ApiResponse<CustomsDeclarationDto>>(`${this.baseUrl}/customs-declarations/${id}`);
  }

  createCustomsDeclaration(request: CreateCustomsDeclarationRequest): Observable<ApiResponse<CustomsDeclarationDto>> {
    return this.http.post<ApiResponse<CustomsDeclarationDto>>(`${this.baseUrl}/customs-declarations`, request);
  }

  payCustomsDuty(id: string, request: PayDutyRequest): Observable<ApiResponse<CustomsDeclarationDto>> {
    return this.http.post<ApiResponse<CustomsDeclarationDto>>(`${this.baseUrl}/customs-declarations/${id}/pay-duty`, request);
  }

  grantCustomsClearance(id: string, request: GrantCustomsClearanceRequest): Observable<ApiResponse<CustomsDeclarationDto>> {
    return this.http.post<ApiResponse<CustomsDeclarationDto>>(`${this.baseUrl}/customs-declarations/${id}/grant-clearance`, request);
  }

  // --- Shipping Consignments & Containers ---
  getConsignments(): Observable<ApiResponse<ShippingConsignmentDto[]>> {
    return this.http.get<ApiResponse<ShippingConsignmentDto[]>>(`${this.baseUrl}/consignments`);
  }

  getConsignment(id: string): Observable<ApiResponse<ShippingConsignmentDto>> {
    return this.http.get<ApiResponse<ShippingConsignmentDto>>(`${this.baseUrl}/consignments/${id}`);
  }

  createConsignment(request: CreateShippingConsignmentRequest): Observable<ApiResponse<ShippingConsignmentDto>> {
    return this.http.post<ApiResponse<ShippingConsignmentDto>>(`${this.baseUrl}/consignments`, request);
  }

  markDeparted(id: string, request: UpdateConsignmentDepartureRequest): Observable<ApiResponse<ShippingConsignmentDto>> {
    return this.http.post<ApiResponse<ShippingConsignmentDto>>(`${this.baseUrl}/consignments/${id}/depart`, request);
  }

  markArrived(id: string, request: UpdateConsignmentArrivalRequest): Observable<ApiResponse<ShippingConsignmentDto>> {
    return this.http.post<ApiResponse<ShippingConsignmentDto>>(`${this.baseUrl}/consignments/${id}/arrive`, request);
  }

  markDelivered(id: string): Observable<ApiResponse<ShippingConsignmentDto>> {
    return this.http.post<ApiResponse<ShippingConsignmentDto>>(`${this.baseUrl}/consignments/${id}/deliver`, {});
  }

  addContainer(consignmentId: string, request: AddContainerRequest): Observable<ApiResponse<ShippingContainerDto>> {
    return this.http.post<ApiResponse<ShippingContainerDto>>(`${this.baseUrl}/consignments/${consignmentId}/containers`, request);
  }

  updateContainerStatus(containerId: string, request: UpdateContainerStatusRequest): Observable<ApiResponse<ShippingContainerDto>> {
    return this.http.patch<ApiResponse<ShippingContainerDto>>(`${this.baseUrl}/containers/${containerId}/status`, request);
  }

  // --- Forex Hedging ---
  getForexContracts(): Observable<ApiResponse<ForexContractDto[]>> {
    return this.http.get<ApiResponse<ForexContractDto[]>>(`${this.baseUrl}/forex-contracts`);
  }

  getForexContract(id: string): Observable<ApiResponse<ForexContractDto>> {
    return this.http.get<ApiResponse<ForexContractDto>>(`${this.baseUrl}/forex-contracts/${id}`);
  }

  createForexContract(request: CreateForexContractRequest): Observable<ApiResponse<ForexContractDto>> {
    return this.http.post<ApiResponse<ForexContractDto>>(`${this.baseUrl}/forex-contracts`, request);
  }

  revalueForexContract(id: string, request: RevalueForexContractRequest): Observable<ApiResponse<ForexContractDto>> {
    return this.http.post<ApiResponse<ForexContractDto>>(`${this.baseUrl}/forex-contracts/${id}/revalue`, request);
  }

  settleForexContract(id: string, request: SettleForexContractRequest): Observable<ApiResponse<ForexContractDto>> {
    return this.http.post<ApiResponse<ForexContractDto>>(`${this.baseUrl}/forex-contracts/${id}/settle`, request);
  }
}
