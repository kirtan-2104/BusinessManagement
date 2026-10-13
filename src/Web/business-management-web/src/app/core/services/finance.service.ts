import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import {
  Account,
  AccountClassification,
  AccountTreeNode,
  CreateAccountRequest,
  UpdateAccountRequest,
  FiscalYear,
  FinancialPeriod,
  CreateFiscalYearRequest,
  JournalEntry,
  JournalEntryStatus,
  JournalSourceType,
  CreateJournalEntryRequest,
  ReverseJournalRequest,
  AccountLedgerStatement,
  TrialBalanceReport
} from '../models/finance.models';

@Injectable({
  providedIn: 'root'
})
export class FinanceService {
  private readonly http = inject(HttpClient);

  // --- Chart of Accounts ---
  getAccounts(classification?: AccountClassification, activeOnly: boolean = false): Observable<ApiResponse<Account[]>> {
    let params = new HttpParams();
    if (classification !== undefined && classification !== null) {
      params = params.set('classification', classification.toString());
    }
    if (activeOnly) {
      params = params.set('activeOnly', 'true');
    }
    return this.http.get<ApiResponse<Account[]>>('/api/v1/finance/accounts', { params });
  }

  getAccountTree(): Observable<ApiResponse<AccountTreeNode[]>> {
    return this.http.get<ApiResponse<AccountTreeNode[]>>('/api/v1/finance/accounts/tree');
  }

  getAccountById(id: string): Observable<ApiResponse<Account>> {
    return this.http.get<ApiResponse<Account>>(`/api/v1/finance/accounts/${id}`);
  }

  createAccount(request: CreateAccountRequest): Observable<ApiResponse<Account>> {
    return this.http.post<ApiResponse<Account>>('/api/v1/finance/accounts', request);
  }

  updateAccount(id: string, request: UpdateAccountRequest): Observable<ApiResponse<Account>> {
    return this.http.put<ApiResponse<Account>>(`/api/v1/finance/accounts/${id}`, request);
  }

  deactivateAccount(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/finance/accounts/${id}/deactivate`, {});
  }

  activateAccount(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/finance/accounts/${id}/activate`, {});
  }

  seedStandardAccounts(): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>('/api/v1/finance/accounts/seed', {});
  }

  // --- Fiscal Years & Financial Periods ---
  getFiscalYears(): Observable<ApiResponse<FiscalYear[]>> {
    return this.http.get<ApiResponse<FiscalYear[]>>('/api/v1/finance/fiscal-years');
  }

  getFiscalYearById(id: string): Observable<ApiResponse<FiscalYear>> {
    return this.http.get<ApiResponse<FiscalYear>>(`/api/v1/finance/fiscal-years/${id}`);
  }

  createFiscalYear(request: CreateFiscalYearRequest): Observable<ApiResponse<FiscalYear>> {
    return this.http.post<ApiResponse<FiscalYear>>('/api/v1/finance/fiscal-years', request);
  }

  closeFiscalYear(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/finance/fiscal-years/${id}/close`, {});
  }

  closePeriod(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/finance/periods/${id}/close`, {});
  }

  lockPeriod(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/finance/periods/${id}/lock`, {});
  }

  reopenPeriod(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/finance/periods/${id}/reopen`, {});
  }

  // --- Journal Entries ---
  getJournals(filter?: {
    branchId?: string;
    status?: JournalEntryStatus;
    sourceType?: JournalSourceType;
    fromDate?: string;
    toDate?: string;
    accountId?: string;
    page?: number;
    pageSize?: number;
  }): Observable<ApiResponse<JournalEntry[]>> {
    let params = new HttpParams()
      .set('page', (filter?.page || 1).toString())
      .set('pageSize', (filter?.pageSize || 20).toString());

    if (filter?.branchId) params = params.set('branchId', filter.branchId);
    if (filter?.status !== undefined && filter?.status !== null) params = params.set('status', filter.status.toString());
    if (filter?.sourceType !== undefined && filter?.sourceType !== null) params = params.set('sourceType', filter.sourceType.toString());
    if (filter?.fromDate) params = params.set('fromDate', filter.fromDate);
    if (filter?.toDate) params = params.set('toDate', filter.toDate);
    if (filter?.accountId) params = params.set('accountId', filter.accountId);

    return this.http.get<ApiResponse<JournalEntry[]>>('/api/v1/finance/journals', { params });
  }

  getJournalById(id: string): Observable<ApiResponse<JournalEntry>> {
    return this.http.get<ApiResponse<JournalEntry>>(`/api/v1/finance/journals/${id}`);
  }

  createDraftJournal(request: CreateJournalEntryRequest): Observable<ApiResponse<JournalEntry>> {
    return this.http.post<ApiResponse<JournalEntry>>('/api/v1/finance/journals/draft', request);
  }

  createAndPostJournal(request: CreateJournalEntryRequest): Observable<ApiResponse<JournalEntry>> {
    return this.http.post<ApiResponse<JournalEntry>>('/api/v1/finance/journals', request);
  }

  postJournal(id: string): Observable<ApiResponse<JournalEntry>> {
    return this.http.post<ApiResponse<JournalEntry>>(`/api/v1/finance/journals/${id}/post`, {});
  }

  reverseJournal(id: string, request: ReverseJournalRequest): Observable<ApiResponse<JournalEntry>> {
    return this.http.post<ApiResponse<JournalEntry>>(`/api/v1/finance/journals/${id}/reverse`, request);
  }

  // --- General Ledger & Trial Balance ---
  getAccountStatement(accountId: string, fromDate?: string, toDate?: string): Observable<ApiResponse<AccountLedgerStatement>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);

    return this.http.get<ApiResponse<AccountLedgerStatement>>(`/api/v1/finance/ledger/accounts/${accountId}/statement`, { params });
  }

  getTrialBalance(asOfDate?: string): Observable<ApiResponse<TrialBalanceReport>> {
    let params = new HttpParams();
    if (asOfDate) params = params.set('asOfDate', asOfDate);

    return this.http.get<ApiResponse<TrialBalanceReport>>('/api/v1/finance/ledger/trial-balance', { params });
  }
}
