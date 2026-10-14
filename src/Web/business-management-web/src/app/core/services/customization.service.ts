import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ApiResponse<T> {
  success: boolean;
  data: T;
  errors: { code: string; message: string; field?: string }[];
  meta?: { page: number; pageSize: number; totalCount: number; totalPages: number };
}

export type CustomFieldType = 'Text' | 'Number' | 'Date' | 'Boolean' | 'Select';
export type WorkflowTriggerCondition = 'AmountGreaterThan' | 'DiscountPercentGreaterThan' | 'CreditLimitExceeded';
export type ApprovalStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

export interface CustomFieldDefinitionDto {
  id: string;
  entityType: string;
  fieldName: string;
  label: string;
  fieldType: CustomFieldType;
  isRequired: boolean;
  defaultValue?: string;
  optionsJson?: string;
  sortOrder: number;
  isActive: boolean;
}

export interface CreateCustomFieldRequest {
  entityType: string;
  fieldName: string;
  label: string;
  fieldType: CustomFieldType;
  isRequired?: boolean;
  defaultValue?: string;
  optionsJson?: string;
  sortOrder?: number;
}

export interface UpdateCustomFieldRequest {
  label: string;
  isRequired: boolean;
  defaultValue?: string;
  optionsJson?: string;
  sortOrder: number;
  isActive: boolean;
}

export interface CustomFieldValueDto {
  id: string;
  entityId: string;
  customFieldDefinitionId: string;
  fieldName: string;
  label: string;
  fieldType: CustomFieldType;
  valueString?: string;
  valueNumber?: number;
  valueDate?: string;
  valueBoolean?: boolean;
}

export interface SetCustomFieldValueRequest {
  customFieldDefinitionId: string;
  valueString?: string;
  valueNumber?: number;
  valueDate?: string;
  valueBoolean?: boolean;
}

export interface LabelOverrideDto {
  id: string;
  category: string;
  key: string;
  defaultValue: string;
  customValue: string;
}

export interface SetLabelOverrideRequest {
  category: string;
  key: string;
  defaultValue: string;
  customValue: string;
}

export interface LabelDictionaryDto {
  labels: Record<string, string>;
}

export interface DocumentTemplateDto {
  id: string;
  documentType: string;
  templateName: string;
  isDefault: boolean;
  headerHtmlOrText?: string;
  footerHtmlOrText?: string;
  termsAndConditions?: string;
  showLogo: boolean;
  primaryColorHex: string;
  fontFamily: string;
  layoutOptionsJson?: string;
}

export interface CreateDocumentTemplateRequest {
  documentType: string;
  templateName: string;
  isDefault?: boolean;
  headerHtmlOrText?: string;
  footerHtmlOrText?: string;
  termsAndConditions?: string;
  showLogo?: boolean;
  primaryColorHex?: string;
  fontFamily?: string;
  layoutOptionsJson?: string;
}

export interface UpdateDocumentTemplateRequest {
  templateName: string;
  isDefault: boolean;
  headerHtmlOrText?: string;
  footerHtmlOrText?: string;
  termsAndConditions?: string;
  showLogo: boolean;
  primaryColorHex: string;
  fontFamily: string;
  layoutOptionsJson?: string;
}

export interface ApprovalRuleDto {
  id: string;
  entityType: string;
  ruleName: string;
  triggerCondition: WorkflowTriggerCondition;
  thresholdValue: number;
  requiredApproverRole: string;
  priority: number;
  isActive: boolean;
}

export interface CreateApprovalRuleRequest {
  entityType: string;
  ruleName: string;
  triggerCondition: WorkflowTriggerCondition;
  thresholdValue: number;
  requiredApproverRole: string;
  priority?: number;
}

export interface UpdateApprovalRuleRequest {
  ruleName: string;
  triggerCondition: WorkflowTriggerCondition;
  thresholdValue: number;
  requiredApproverRole: string;
  priority: number;
  isActive: boolean;
}

export interface ApprovalRequestDto {
  id: string;
  entityType: string;
  entityId: string;
  ruleId: string;
  ruleName: string;
  requiredApproverRole: string;
  triggerValue: number;
  status: ApprovalStatus;
  requestedBy: string;
  requestedAt: string;
  reviewedBy?: string;
  reviewedAt?: string;
  comments?: string;
}

export interface ReviewApprovalRequest {
  approve: boolean;
  comments?: string;
}

@Injectable({
  providedIn: 'root'
})
export class CustomizationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  // Custom Fields
  getCustomFields(entityType?: string): Observable<ApiResponse<CustomFieldDefinitionDto[]>> {
    let params = new HttpParams();
    if (entityType) params = params.set('entityType', entityType);
    return this.http.get<ApiResponse<CustomFieldDefinitionDto[]>>(`${this.baseUrl}/customization/fields`, { params });
  }

  createCustomField(req: CreateCustomFieldRequest): Observable<ApiResponse<CustomFieldDefinitionDto>> {
    return this.http.post<ApiResponse<CustomFieldDefinitionDto>>(`${this.baseUrl}/customization/fields`, req);
  }

  updateCustomField(id: string, req: UpdateCustomFieldRequest): Observable<ApiResponse<CustomFieldDefinitionDto>> {
    return this.http.put<ApiResponse<CustomFieldDefinitionDto>>(`${this.baseUrl}/customization/fields/${id}`, req);
  }

  deleteCustomField(id: string): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/customization/fields/${id}`);
  }

  getEntityCustomValues(entityId: string): Observable<ApiResponse<CustomFieldValueDto[]>> {
    return this.http.get<ApiResponse<CustomFieldValueDto[]>>(`${this.baseUrl}/customization/fields/values/${entityId}`);
  }

  setEntityCustomValues(entityId: string, entityType: string, values: SetCustomFieldValueRequest[]): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/customization/fields/values/${entityId}?entityType=${entityType}`, values);
  }

  // Labels & Terminology
  getLabels(category?: string): Observable<ApiResponse<LabelOverrideDto[]>> {
    let params = new HttpParams();
    if (category) params = params.set('category', category);
    return this.http.get<ApiResponse<LabelOverrideDto[]>>(`${this.baseUrl}/customization/labels`, { params });
  }

  getLabelDictionary(): Observable<ApiResponse<LabelDictionaryDto>> {
    return this.http.get<ApiResponse<LabelDictionaryDto>>(`${this.baseUrl}/customization/labels/dictionary`);
  }

  setLabelOverride(req: SetLabelOverrideRequest): Observable<ApiResponse<LabelOverrideDto>> {
    return this.http.post<ApiResponse<LabelOverrideDto>>(`${this.baseUrl}/customization/labels`, req);
  }

  resetLabelOverride(key: string): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/customization/labels/${encodeURIComponent(key)}`);
  }

  // Document Templates
  getDocumentTemplates(documentType?: string): Observable<ApiResponse<DocumentTemplateDto[]>> {
    let params = new HttpParams();
    if (documentType) params = params.set('documentType', documentType);
    return this.http.get<ApiResponse<DocumentTemplateDto[]>>(`${this.baseUrl}/customization/templates`, { params });
  }

  getDefaultDocumentTemplate(documentType: string): Observable<ApiResponse<DocumentTemplateDto>> {
    return this.http.get<ApiResponse<DocumentTemplateDto>>(`${this.baseUrl}/customization/templates/default/${documentType}`);
  }

  createDocumentTemplate(req: CreateDocumentTemplateRequest): Observable<ApiResponse<DocumentTemplateDto>> {
    return this.http.post<ApiResponse<DocumentTemplateDto>>(`${this.baseUrl}/customization/templates`, req);
  }

  updateDocumentTemplate(id: string, req: UpdateDocumentTemplateRequest): Observable<ApiResponse<DocumentTemplateDto>> {
    return this.http.put<ApiResponse<DocumentTemplateDto>>(`${this.baseUrl}/customization/templates/${id}`, req);
  }

  deleteDocumentTemplate(id: string): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/customization/templates/${id}`);
  }

  // Workflow Approvals
  getRules(entityType?: string): Observable<ApiResponse<ApprovalRuleDto[]>> {
    let params = new HttpParams();
    if (entityType) params = params.set('entityType', entityType);
    return this.http.get<ApiResponse<ApprovalRuleDto[]>>(`${this.baseUrl}/workflow/rules`, { params });
  }

  createRule(req: CreateApprovalRuleRequest): Observable<ApiResponse<ApprovalRuleDto>> {
    return this.http.post<ApiResponse<ApprovalRuleDto>>(`${this.baseUrl}/workflow/rules`, req);
  }

  updateRule(id: string, req: UpdateApprovalRuleRequest): Observable<ApiResponse<ApprovalRuleDto>> {
    return this.http.put<ApiResponse<ApprovalRuleDto>>(`${this.baseUrl}/workflow/rules/${id}`, req);
  }

  deleteRule(id: string): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/workflow/rules/${id}`);
  }

  getPendingApprovals(entityType?: string): Observable<ApiResponse<ApprovalRequestDto[]>> {
    let params = new HttpParams();
    if (entityType) params = params.set('entityType', entityType);
    return this.http.get<ApiResponse<ApprovalRequestDto[]>>(`${this.baseUrl}/workflow/pending`, { params });
  }

  getApprovalRequest(id: string): Observable<ApiResponse<ApprovalRequestDto>> {
    return this.http.get<ApiResponse<ApprovalRequestDto>>(`${this.baseUrl}/workflow/requests/${id}`);
  }

  reviewApproval(id: string, req: ReviewApprovalRequest): Observable<ApiResponse<ApprovalRequestDto>> {
    return this.http.post<ApiResponse<ApprovalRequestDto>>(`${this.baseUrl}/workflow/requests/${id}/review`, req);
  }
}
