import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ApiResponse<T> {
  success: boolean;
  data: T;
  errors: { code: string; message: string; field?: string }[];
  meta?: { page: number; pageSize: number; totalCount: number; totalPages: number };
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface AiToolExecutionDto {
  toolName: string;
  arguments: Record<string, any>;
  success: boolean;
  resultSummary?: string;
  executionDurationMs: number;
}

export interface AiDataCardDto {
  cardType: 'KpiSummary' | 'Table' | 'AlertList' | 'MetricsGrid';
  title: string;
  subtitle?: string;
  data: any;
}

export interface AiSuggestionDto {
  label: string;
  prompt: string;
  category: string;
}

export interface AiChatMessage {
  role: 'user' | 'assistant' | 'system' | 'tool';
  content: string;
  timestamp: string;
  toolCalls?: AiToolExecutionDto[];
  dataCards?: AiDataCardDto[];
}

export interface AiChatRequest {
  message: string;
  history?: AiChatMessage[];
  moduleContext?: string;
}

export interface AiChatResponse {
  message: string;
  toolExecutions: AiToolExecutionDto[];
  dataCards: AiDataCardDto[];
  suggestions: AiSuggestionDto[];
  executionTimeMs: number;
  timestamp: string;
}

export interface AiToolMetadataDto {
  name: string;
  description: string;
  requiredPermission?: string;
  isAuthorized: boolean;
  parameters: Record<string, string>;
}

export interface AuditLogDto {
  id: string;
  tenantId: string;
  userId?: string;
  action: string;
  entityName: string;
  entityId: string;
  oldValues?: string;
  newValues?: string;
  timestampUtc: string;
}

@Injectable({
  providedIn: 'root'
})
export class AiAssistantService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/ai-assistant';

  chat(request: AiChatRequest): Observable<ApiResponse<AiChatResponse>> {
    return this.http.post<ApiResponse<AiChatResponse>>(`${this.baseUrl}/chat`, request);
  }

  getTools(): Observable<ApiResponse<AiToolMetadataDto[]>> {
    return this.http.get<ApiResponse<AiToolMetadataDto[]>>(`${this.baseUrl}/tools`);
  }

  getSuggestions(category?: string): Observable<ApiResponse<AiSuggestionDto[]>> {
    let params = new HttpParams();
    if (category) params = params.set('category', category);
    return this.http.get<ApiResponse<AiSuggestionDto[]>>(`${this.baseUrl}/suggestions`, { params });
  }

  getHistory(page = 1, pageSize = 10): Observable<ApiResponse<PagedResult<AuditLogDto>>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<ApiResponse<PagedResult<AuditLogDto>>>(`${this.baseUrl}/history`, { params });
  }
}
