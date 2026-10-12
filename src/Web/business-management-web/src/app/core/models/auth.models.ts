export interface ApiResponse<T> {
  success: boolean;
  data: T;
  errors: ApiError[];
  meta?: PaginationMeta;
}

export interface ApiError {
  code: string;
  message: string;
  field?: string;
}

export interface PaginationMeta {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface LoginRequest {
  email: string;
  password: string;
  tenantCode?: string;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserProfile;
}

export interface UserProfile {
  id: string;
  tenantId: string;
  email: string;
  fullName: string;
  phoneNumber?: string;
  roles: string[];
  permissions: string[];
  branchIds: string[];
}

export interface User {
  id: string;
  tenantId: string;
  email: string;
  fullName: string;
  phoneNumber?: string;
  isActive: boolean;
  lastLoginAt?: string;
  roles: string[];
  branchIds: string[];
}

export interface CreateUserRequest {
  email: string;
  fullName: string;
  password: string;
  phoneNumber?: string;
  roleIds: string[];
  branchIds?: string[];
}

export interface UpdateUserRequest {
  fullName: string;
  phoneNumber?: string;
  roleIds: string[];
  branchIds?: string[];
}

export interface Role {
  id: string;
  tenantId: string;
  name: string;
  description?: string;
  isSystemRole: boolean;
  permissions: string[];
}

export interface CreateRoleRequest {
  name: string;
  description?: string;
  permissionCodes: string[];
}

export interface UpdateRoleRequest {
  name: string;
  description?: string;
  permissionCodes: string[];
}

export interface Permission {
  id: string;
  code: string;
  module: string;
  description: string;
}
